using System.Buffers.Binary;
using System.IO;
using System.Windows;
namespace DQMJoker3Pro;

internal partial class Monster
{
    static readonly Lazy<Dictionary<uint,uint>> bases=new(()=>Profile.Read("SpeciesCode").ToDictionary(r=>uint.Parse(r[0]),r=>uint.Parse(r[1])));
    static uint ShiftCode(uint x,int count){
        for(int i=0;i<8*count;i++)x=(x>>1)^((x&1)==0?0:0xedb88320u);
        return x;
    }
    static int TextLength(byte[] r,int p){
        int n=0;
        while(n<22 && (r[p+n]!=0||r[p+n+1]!=0))n+=2;
        return n;
    }
    // Contribution of the non-null UTF-16 code units, independent of remaining name padding.
    public static uint ComputeCode(uint serial,byte[] r)
    {
        if(r.Length!=236 || serial is 0 or uint.MaxValue ||
           !bases.Value.TryGetValue(BitConverter.ToUInt16(r,24),out uint code))
            throw new InvalidDataException((Lang.English ? "Unknown serial number or species." : "Serie o especie sin referencia."));
        int n=TextLength(r,0);
        if(n==0)throw new InvalidDataException((Lang.English ? "Choose a nickname to calculate the code." : "Elige un apodo para calcular el código."));
        uint c=uint.MaxValue,len=0x3c9acf44;
        for(int j=0;j<n;j++){
            c=ShiftCode(c^r[j],1);
            if(j>=2 && (j&1)==0)len=ShiftCode(len,2)^0x9fce69ba;
        }
        code^=len^ShiftCode(c,92)^ShiftCode(uint.MaxValue,96);
        var data=new byte[96];
        void Mix(int p,int q,int size){for(int i=0;i<size;i++)data[q+i]^=r[p+i];}
        BinaryPrimitives.WriteUInt32LittleEndian(data,serial);
        Mix(42,12,1);
        for(int j=0;j<6;j++){Mix(StatLocations[j],16+j*4,2);Mix(128+2*j,40+4*j,2);}
        Mix(44,72,4);Mix(64,46,18);
        for(int j=0;j<7;j++)Mix(82+4*j,54+2*j,2);
        for(int j=0;j<2;j++){
            int p=140+j*32,q=12+j*32;
            Mix(p,q,2+TextLength(r,p+2));Mix(p+26,q+26,6);
        }
        Mix(57,84,1);Mix(56,88,1);data[92]^=(byte)(r[61]>>2);
        uint diff=0;
        foreach(byte v in data)diff=ShiftCode(diff^v,1);
        return code^diff^((r[60]&1)!=0?0xae689191u:0);
    }
    internal static byte[] WithCode(uint serial,byte[] source){
        var r=source.ToArray();
        uint value=ComputeCode(serial,r);
        if(!Specimen.Typical(r)){
            if(!Specimen.Blank(r))throw new InvalidDataException((Lang.English ? "Unknown format. Use Restore from backup." : "Formato desconocido. Usa Recuperar de copia."));
            r[58]=136;
            r[52]=(byte)Random.Shared.Next(256);
        }
        var pieces=Pieces(r);
        string order=Selector(r);
        foreach(char ch in "ADBC"){pieces[order.IndexOf(ch)]=(byte)(value&255);value>>=8;}
        r[52]=pieces[0];r[53]=pieces[1];r[59]=pieces[2];r[60]=(byte)((r[60]&3)|((pieces[3]&63)<<2));
        r[61]=(byte)((r[61]&252)|(pieces[3]>>6));r[63]=pieces[4];
        return r;
    }
    public bool CodeMatches(){
        var r=Data.ReadValue(mAddress,236);
        try{return Specimen.Typical(r)&&StoredCode(r)==ComputeCode(Serial,r);}
        catch(InvalidDataException){return false;}
    }
    public string CodeState=>CodeMatches()?(Lang.English ? "Matches" : "Coincide"):EmptyPattern?(Lang.English ? "Missing" : "Ausente"):(Lang.English ? "Review" : "Revisar");
    void SetBase(int offset,uint value,uint min){
        Util.WriteNumber(mAddress+(uint)offset,2,value,min,9999);
        PropertyChanged?.Invoke(this,new(nameof(CodeState)));
        PropertyChanged?.Invoke(this,new(nameof(StatMeters)));
    }
    public bool NeedsCodeRecovery=>!CodeMatches() || (DoubleStar && Lv==120 && (NextExp!=0||Exp<GameTables.Threshold(Type.Value,119)));
    public byte[] RecoveryPlan(){
        if(Lv<1 || Lv>LevelLimit || Plus>100 || (DoubleStar&&Plus!=100) || !SeedsValid)
            throw new InvalidDataException((Lang.English ? "Check level, synthesis and seeds before rebuilding." : "Revisa el nivel, la síntesis y las simientes antes de reconstruir."));
        var r=Data.ReadValue(mAddress,236);
        if(DoubleStar && Lv==120){
            uint min=GameTables.Threshold(Type.Value,119);
            if(min==0)throw new InvalidDataException((Lang.English ? "No EXP curve for this species." : "Sin curva para esta especie."));
            BinaryPrimitives.WriteUInt32LittleEndian(r.AsSpan(44),Math.Max(min,Exp));
            Array.Clear(r,48,4);
        }
        return WithCode(Serial,r);
    }
    public string RecoveryChanges(byte[] next){
        if(!NeedsCodeRecovery)return (Lang.English ? "Nothing to rebuild." : "Sin diferencias que reconstruir.");
        var msg=(Lang.English ? $"No. {Serial} · {Name} · Lv. {Lv} · {CodeState}" : $"N.º {Serial} · {Name} · Nv. {Lv} · {CodeState}");
        if(!CodeMatches())msg+=(Lang.English ? " → rebuild code" : " → reconstruir código");
        if(Exp!=BitConverter.ToUInt32(next,44))msg+=$" · EXP {Exp:N0} → {BitConverter.ToUInt32(next,44):N0}";
        if(NextExp!=BitConverter.ToUInt32(next,48))msg+=(Lang.English ? $" · Threshold {NextExp:N0} → 0" : $" · Umbral {NextExp:N0} → 0");
        return msg;
    }
    public void Rebuild(){
        if(!NeedsCodeRecovery)return;
        var next=RecoveryPlan();
        Data.WriteValue(mAddress+44,next[44..64]);
        PropertyChanged?.Invoke(this,new(string.Empty));
    }
}
public partial class MainWindow
{
    void RebuildOne(object sender,RoutedEventArgs e){
        if(ReviewGrid.SelectedItem is Finding f)ShowRecovery([f.Target]);
        else MessageBox.Show((Lang.English ? "Select a review row." : "Selecciona una fila de la revisión."));
    }
    void RebuildVisible(object sender,RoutedEventArgs e)=>ShowRecovery(ReviewGrid.Items.Cast<Finding>().Select(x=>x.Target));
    void ShowRecovery(IEnumerable<Monster> list){
        var pending=new List<Monster>();var lines=new List<string>();
        foreach(var m in list.Where(x=>x.NeedsCodeRecovery)){
            try{var plan=m.RecoveryPlan();lines.Add(m.RecoveryChanges(plan));pending.Add(m);}
            catch(InvalidDataException ex){lines.Add((Lang.English ? $"Skipped · No. {m.Serial} · {ex.Message}" : $"Omitido · n.º {m.Serial} · {ex.Message}"));}
        }
        var p=PanelFor((Lang.English ? $"Local rebuild · {pending.Count} changes" : $"Reconstrucción local · {pending.Count} cambios"),(Lang.English ? "Review the list and save a separate copy. Stats and family are preserved. For ★★ at level 120 this may raise EXP to the minimum and clear the threshold. Origin and eligibility remain unverified." : "Revisa la lista y guarda una copia aparte. La función conserva los atributos y la familia. En ★★ de nivel 120 puede ajustar la EXP al mínimo y poner a cero el umbral. No verifica el origen ni garantiza la aceptación en el juego."));
        Caption(p,lines.Count==0?(Lang.English ? "No pending codes or level 120 thresholds." : "No hay códigos ni umbrales de nivel 120 pendientes."):string.Join("\n",lines));
        if(pending.Count==0){DialogFor(p);return;}
        DialogFor(p,()=>{foreach(var m in pending)m.Rebuild();RefreshTab();});
    }
}

internal partial class SaveData
{
    // Keep eligibility across temporarily empty inputs while the user is typing.
    readonly Dictionary<int,uint> pendingCodes=new();
    void UpdateEditedCode(int address,int offset,byte[] before)
    {
        if(mBuffer==null)return;
        int slot=address-offset;
        int pos=offset-4;
        // Full records, transfers, explicit restoration and raw code writes carry their own codes.
        if(pos<0 || pos+before.Length>204 || before.Length>24 ||
           (pos<64 && pos+before.Length>52 && !(before.Length==1 && pos is 56 or 57 or 61)
            && !(pos==54 && before.Length==2))){
            pendingCodes.Remove(slot);
            return;
        }
        uint serial=BitConverter.ToUInt32(mBuffer,slot);
        var row=mBuffer.AsSpan(slot+4,236).ToArray();
        if(serial is 0 or uint.MaxValue || !Specimen.Typical(row))return;
        if(!pendingCodes.TryGetValue(slot,out var previous) || previous!=serial){
            var original=row.ToArray();
            before.CopyTo(original,pos);
            try{
                if(!Specimen.Typical(original) || Monster.StoredCode(original)!=Monster.ComputeCode(serial,original))return;
            }catch(InvalidDataException){return;}
        }
        try{
            var updated=Monster.WithCode(serial,row);
            // Do not call another write operation or recursively record a second user action.
            updated.AsSpan(52,12).CopyTo(mBuffer.AsSpan(slot+4+52,12));
            pendingCodes.Remove(slot);
        }catch(InvalidDataException){pendingCodes[slot]=serial;}
    }
}
