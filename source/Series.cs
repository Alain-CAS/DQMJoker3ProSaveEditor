using System.IO;
using System.Buffers.Binary;
namespace DQMJoker3Pro;

internal partial class Monster
{
    // A,D,B,C son los bytes del CRC de menor a mayor peso. X se conserva.
    static readonly string[] Order={"ABDXC","ACBXD","DBCAX","DXCBA","BCAXD","BXDCA","CDBAX","CBDAX","XABCD","XACDB"};
    static string Selector(byte[] r)
    {
        if(r.Length!=236 || !Specimen.Typical(r))throw new InvalidDataException((Lang.English ? "Unrecognised selector. Cannot calculate serial change." : "La ficha no tiene un selector reconocido. No se puede calcular el cambio de serie."));
        return Order[r[58]-128];
    }
    static byte[] Pieces(byte[] r)=>[r[52],r[53],r[59],(byte)((r[60]>>2)|((r[61]&3)<<6)),r[63]];
    public static uint StoredCode(byte[] r)
    {
        var order=Selector(r);
        var p=Pieces(r);
        uint value=0;
        foreach(char c in "CBDA")value=(value<<8)|p[order.IndexOf(c)];
        return value;
    }
    public static byte[] ChangeSeries(byte[] r,uint from,uint to)
    {
        if(from is 0 or uint.MaxValue || to is 0 or uint.MaxValue)throw new InvalidDataException((Lang.English ? "Reserved serial number." : "Serie reservada."));
        string order=Selector(r);
        var p=Pieces(r);
        // Diferencia lineal de dos CRC32. Los demás campos deben ser idénticos.
        uint delta=from^to;
        for(int i=0;i<96*8;i++)delta=(delta>>1)^((delta&1)!=0?0xedb88320u:0);
        foreach(char c in "ADBC"){p[order.IndexOf(c)]^=(byte)(delta&255);delta>>=8;}
        var copy=(byte[])r.Clone();
        copy[52]=p[0];copy[53]=p[1];copy[59]=p[2];copy[60]=(byte)((r[60]&3)|((p[3]&63)<<2));
        copy[61]=(byte)((r[61]&252)|(p[3]>>6));copy[63]=p[4];
        return copy;
    }
    public byte[] SeriesCopy()
    {
        uint last=Math.Max(Data.ReadNumber(0x3bc,4),Occupied().Where(x=>x!=uint.MaxValue).Max());
        if(last>=uint.MaxValue-1)throw new InvalidDataException((Lang.English ? "No serial available." : "No hay una serie disponible."));
        var row=Data.ReadValue(mAddress,236);
        if(Data.Start is not {} start || BitConverter.ToUInt32(start,(int)mAddress-4)!=Serial ||
            !start.AsSpan((int)mAddress,236).SequenceEqual(row))
            throw new InvalidDataException((Lang.English ? "Select an original record unmodified this session." : "Selecciona una ficha original sin cambios en esta sesión."));
        return PackRecord(last+1,ChangeSeries(row,Serial,last+1));
    }
}
