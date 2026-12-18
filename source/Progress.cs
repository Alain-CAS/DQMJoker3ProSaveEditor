using System.IO;
using System.Windows;

namespace DQMJoker3Pro;

internal partial class Monster
{
    static readonly int[] StatLocations=[26,28,34,36,38,40];
    static string[] StatLabels=>[(Lang.English ? "Max HP" : "PV máximos"),(Lang.English ? "Max MP" : "PM máximos"),(Lang.English ? "Attack" : "Ataque"),(Lang.English ? "Defence" : "Defensa"),(Lang.English ? "Agility" : "Agilidad"),(Lang.English ? "Wisdom" : "Sabiduría")];
    public static byte[] StatCode(byte[] source,byte[] current)
    {
        if(source.Length!=236 || current.Length!=236)throw new InvalidDataException((Lang.English ? "Incorrect length." : "Longitud incorrecta."));
        var order=Selector(source);
        var result=(byte[])current.Clone();
        var pieces=Pieces(source);
        // Las diferencias del CRC se combinan con XOR. La constante inicial se cancela.
        Span<byte> data=stackalloc byte[96];
        data.Clear();
        for(int i=0;i<6;i++){
            int p=StatLocations[i];
            data[16+4*i]=(byte)(source[p]^current[p]);
            data[17+4*i]=(byte)(source[p+1]^current[p+1]);
        }
        uint diff=0;
        foreach(byte x in data){
            diff^=x;
            for(int j=0;j<8;j++)diff=(diff>>1)^((diff&1)!=0?0xedb88320u:0);
        }
        foreach(char c in "ADBC"){pieces[order.IndexOf(c)]^=(byte)(diff&255);diff>>=8;}
        result[52]=pieces[0];result[53]=pieces[1];result[59]=pieces[2];
        result[60]=(byte)((source[60]&3)|((pieces[3]&63)<<2));
        result[61]=(byte)((source[61]&252)|(pieces[3]>>6));result[63]=pieces[4];
        return result;
    }
    byte[] StatsSource()
    {
        if(Data.Start is not {} start || Serial==0 || BitConverter.ToUInt32(start,(int)mAddress-4)!=Serial)
            throw new InvalidDataException((Lang.English ? "Select a monster present when the save was opened." : "Selecciona una ficha existente al abrir la partida."));
        var original=start.AsSpan((int)mAddress,236).ToArray();
        if(!Specimen.Typical(original))throw new InvalidDataException((Lang.English ? "Missing initial code. A valid original is required." : "La ficha inicial carece de un código reconocible. Se necesita un original válido."));
        var now=Data.ReadValue(mAddress,236);
        for(int p=0;p<236;p++){
            if(p is >=26 and <=29 or >=34 and <=41 or 52 or 53 or 59 or 60 or 61 or 63)continue;
            if(original[p]!=now[p])throw new InvalidDataException((Lang.English ? "Other changes detected. Open an unmodified copy and edit only the six base stats." : "Hay otros cambios en esta ficha. Parte de una copia sin modificar y edita solo los seis atributos base."));
        }
        if((original[60]&3)!=(now[60]&3)||(original[61]&252)!=(now[61]&252))
            throw new InvalidDataException((Lang.English ? "Other flags changed. Reopen the original." : "Han cambiado otras marcas de la ficha. Reabre el original."));
        if(Pieces(original)[Selector(original).IndexOf('X')]!=Pieces(now)[Selector(original).IndexOf('X')])
            throw new InvalidDataException((Lang.English ? "Auxiliary value changed." : "Se modificó el valor auxiliar."));
        return original;
    }
    public string StatPreview()
    {
        var original=StatsSource();
        var now=Data.ReadValue(mAddress,236);
        var updated=StatCode(original,now);
        var lines=new List<string>();
        for(int i=0;i<6;i++){
            int p=StatLocations[i];var old=BitConverter.ToUInt16(original,p);var next=BitConverter.ToUInt16(now,p);
            if(old!=next)lines.Add($"{StatLabels[i]}    {old} → {next}");
        }
        if(updated.SequenceEqual(now))return lines.Count==0?(Lang.English ? "Base stats unchanged." : "Sin cambios en los atributos base."):(Lang.English ? "Calculation already applied." : "El cálculo ya está aplicado.");
        if(lines.Count==0)lines.Add((Lang.English ? "Restore original code." : "Restaurar el código de apertura."));
        lines.Add((Lang.English ? $"Code    {StoredCode(now):X8} → {StoredCode(updated):X8}" : $"Código    {StoredCode(now):X8} → {StoredCode(updated):X8}"));
        return string.Join("\n",lines);
    }
    public bool StatPending()
    {
        try{var now=Data.ReadValue(mAddress,236);return !now.SequenceEqual(StatCode(StatsSource(),now));}
        catch(InvalidDataException){return false;}
    }
    public void ApplyStatCode()
    {
        var original=StatsSource();
        var now=Data.ReadValue(mAddress,236);
        var updated=StatCode(original,now);
        if(!updated.SequenceEqual(now))Data.WriteValue(mAddress+52,updated[52..64]);
    }
    public static string StoryStars()
    {
        bool Flag(uint i)=>Data.ReadBit(0x250+i/8,i%8);
        var state=Flag(1123)&&Flag(1286)?(Lang.English ? "Unlock detected" : "Desbloqueo detectado"):!Flag(1123)&&!Flag(1286)?(Lang.English ? "Unlock not detected" : "Sin desbloqueo detectado"):(Lang.English ? "Different flags · check in game" : "Marcas distintas · comprobar en el juego");
        return (Lang.English ? $"Story · {state}\nHogan precondition {(Flag(1906)?(Lang.English ? "active" : "activa"):(Lang.English ? "inactive" : "inactiva"))} · Dialogue {(Flag(1286)?(Lang.English ? "recorded" : "registrado"):(Lang.English ? "pending" : "pendiente"))} · ★★ synthesis {(Flag(1123)?(Lang.English ? "active" : "activa"):(Lang.English ? "inactive" : "inactiva"))}" : $"Historia · {state}\nFase previa de Hogan {(Flag(1906)?(Lang.English ? "active" : "activa"):(Lang.English ? "inactive" : "inactiva"))} · Diálogo {(Flag(1286)?(Lang.English ? "recorded" : "registrado"):(Lang.English ? "pending" : "pendiente"))} · Síntesis ★★ {(Flag(1123)?(Lang.English ? "active" : "activa"):(Lang.English ? "inactive" : "inactiva"))}");
    }
}
public partial class MainWindow
{
    void RecalculateClick(object sender,RoutedEventArgs e)
    {
        if(Pick() is Monster m)Attempt(()=>ShowRecovery([m]));
    }
}
