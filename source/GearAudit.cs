namespace DQMJoker3Pro;

internal sealed record GearAudit(string[] Errors,string[] Warnings,string[] Accessories,string[] Seals,string[] Equipped)
{
    static SaveData D=>SaveData.Instance();
    static string L(string es,string en)=>Lang.English?en:es;
    public string Summary=>L($"{Errors.Length} errores · {Warnings.Length} avisos", $"{Errors.Length} errors · {Warnings.Length} warnings");

    // Each byte is checked separately. Even serial numbers reverse their order.
    static (uint First,uint Second) Pair(params uint[] words){
        uint c=uint.MaxValue;
        foreach(uint word in words){
            c^=word;
            for(int i=0;i<32;i++) c=(c>>1)^((c&1)==0?0u:0xedb88320u);
        }
        c=~c;
        uint hi=(c>>24)^(words.Length==6?0x96u:0xd3u);
        uint lo=((c>>16)&255)^(words.Length==6?0xb3u:0x65u);
        return (words[0]&1)==0?(lo,hi):(hi,lo);
    }
    static uint U(uint a,uint n=2)=>D.ReadNumber(a,n);
    static (uint First,uint Second) PieceCode(uint a)=>Pair(U(a,4),U(a+4),U(a+6,1),U(a+8),U(a+10),U(a+12));
    static (uint First,uint Second) SealCode(uint a)=>Pair(U(a,4),U(a+4,4),U(a+9,1),U(a+10));
    static bool PieceOK(uint a)=>PieceCode(a)==(U(a+7,1),U(a+14));
    static bool SealOK(uint a)=>SealCode(a)==(U(a+8,1),U(a+12,4));
    internal static void UpdateSeal(uint a){
        var pair=SealCode(a);
        D.WriteNumber(a+8,1,pair.First);
        D.WriteNumber(a+12,4,pair.Second);
    }
    internal static void UpdateGear(uint a){
        var pair=PieceCode(a);
        D.WriteNumber(a+7,1,pair.First);
        D.WriteNumber(a+14,2,pair.Second);
    }
    // Only repair the exact 7.5 failure pattern. Leave other errors for review.
    static bool Legacy(uint a,bool seal){
        var pair=seal?SealCode(a):PieceCode(a);
        uint first=U(a+(seal?8u:7u),1),second=U(a+(seal?12u:14u),seal?4u:2u);
        return first!=pair.First && (first^second)==(pair.First^pair.Second);
    }
    public static int RepairLegacy(bool apply){
        var gear=Gear.Inventory().Where(g=>Legacy(g.Address,false)).Select(g=>g.Address).ToArray();
        var seals=Gear.Seals().Where(s=>Legacy(s.Address,true)).Select(s=>s.Address).ToArray();
        var worn=Wearers().Where(w=>U(w.Address,4)!=0&&Legacy(w.Address,false)).Select(w=>w.Address).ToArray();
        if(apply){
            foreach(var a in gear.Concat(worn))UpdateGear(a);
            foreach(var a in seals)UpdateSeal(a);
        }
        return gear.Length+seals.Length+worn.Length;
    }
    internal static IEnumerable<(uint Address,string Label)> Wearers(uint serial=0){
        for(uint i=0;i<500;i++){
            uint a=1000+240*i, id=U(a,4), equipment=a+224;
            if(id==0||U(a+28)==0)continue;
            uint worn=U(equipment,4);
            if(serial!=0 ? worn!=serial : worn==0 && !D.ReadValue(equipment,16).Any(x=>x!=0))continue;
            yield return (equipment,$"#{id} {D.ReadText(a+4,22)}");
        }
    }
    public static GearAudit Run(){
        var gears=Gear.Inventory();var seals=Gear.Seals();
        var byId=gears.ToLookup(g=>g.Serial);var bySeal=seals.ToLookup(s=>s.Serial);
        var errors=new List<string>();var notes=new List<string>();
        var pieces=new List<string>();var marks=new List<string>();var equipped=new List<string>();
        string code=L("Código incorrecto","Code mismatch"),dup=L("Identificador duplicado","Duplicate ID");
        string ok=L("Correcto","OK");
        void Row(List<string> output,string label,List<string> issues){
            string row=label+"   ·   "+(issues.Count==0?ok:string.Join(" / ",issues));
            output.Add(row);
            if(issues.Count!=0)errors.Add(row);
        }
        foreach(var g in gears){
            var issues=new List<string>();
            if(!PieceOK(g.Address))issues.Add(code);
            if(byId[g.Serial].Count()!=1)issues.Add(dup);
            if(g.Kind is <195 or >288 || Info.Instance().Search(Info.Instance().Item,g.Kind)==null)
                issues.Add(L("Tipo desconocido","Unknown type"));
            if(g.Slots>3)issues.Add(L("Más de 3 ranuras","More than 3 slots"));
            for(uint j=0;j<3;j++){
                uint kind=U(g.Address+8+2*j);
                var linked=seals.Where(s=>s.Owner==g.Serial&&U(s.Address+9,1)==j).ToArray();
                string slot=L($"Ranura {j+1}",$"Slot {j+1}");
                if(j>=g.Slots && kind!=0)issues.Add(slot+L(" cerrada"," locked"));
                if(kind!=0&&!Gear.IsSeal(kind))issues.Add(slot+L(" desconocida"," unknown"));
                if(kind==0?linked.Length!=0:linked.Length!=1||linked[0].Kind!=kind)
                    issues.Add(slot+L(" sin vínculo único correcto"," missing a unique matching seal"));
            }
            Row(pieces,L("Accesorio","Accessory")+$" #{g.Serial} · {g.Name}",issues);
        }
        foreach(var s in seals){
            var issues=new List<string>();
            if(!SealOK(s.Address))issues.Add(code);
            if(bySeal[s.Serial].Count()!=1)issues.Add(dup);
            if(!Gear.IsSeal(s.Kind))issues.Add(L("Tipo desconocido","Unknown type"));
            uint pos=U(s.Address+9,1);
            if(s.Owner!=0){
                var owners=byId[s.Owner].ToArray();
                if(owners.Length!=1)issues.Add(L("Accesorio ausente o duplicado","Missing or duplicate accessory"));
                else if(pos>=3||pos>=owners[0].Slots||U(owners[0].Address+8+2*pos)!=s.Kind)
                    issues.Add(L("Ranura incompatible","Slot mismatch"));
                else if(seals.Count(t=>t.Owner==s.Owner&&U(t.Address+9,1)==pos)>1)
                    issues.Add(L("Ranura repetida","Duplicate slot"));
            }else if(pos!=0)notes.Add(L($"Sello #{s.Serial} libre con posición guardada",$"Free seal #{s.Serial} retains a slot"));
            string at=s.Owner==0?L("Libre","Free"):L($"Accesorio #{s.Owner} · ranura {pos+1}",$"Accessory #{s.Owner} · slot {pos+1}");
            Row(marks,$"#{s.Serial} {s.Name} · {at}",issues);
        }
        foreach(var group in Wearers().GroupBy(w=>U(w.Address,4))){
            if(group.Count()>1 && group.Key!=0)
                notes.Add(L("Accesorio compartido","Shared accessory")+$" #{group.Key} · "+string.Join(", ",group.Select(w=>w.Label)));
            foreach(var w in group){
                var issues=new List<string>();
                if(!PieceOK(w.Address))issues.Add(code);
                var found=byId[group.Key].ToArray();
                string label=w.Label+L(" · Accesorio #"," · Accessory #")+group.Key;
                if(found.Length!=1)issues.Add(L("Ausente o duplicado en la bolsa","Missing or duplicated in bag"));
                else if(!Enumerable.Range(4,10).Where(i=>i!=7).All(i=>U(w.Address+(uint)i,1)==U(found[0].Address+(uint)i,1)))
                    notes.Add(label+L(" · La copia equipada difiere de la bolsa"," · Equipped copy differs from bag"));
                Row(equipped,label,issues);
            }
        }
        return new(errors.ToArray(),notes.ToArray(),pieces.ToArray(),marks.ToArray(),equipped.ToArray());
    }
}
