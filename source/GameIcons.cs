using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace DQMJoker3Pro;

internal static class GameIcons
{
    static readonly Dictionary<uint,(int width,int height,byte[] pixels)> rows=new();
    static readonly Dictionary<(uint,bool),BitmapSource> images=new();
    static GameIcons()
    {
        using var r=new BinaryReader(typeof(GameIcons).Assembly.GetManifestResourceStream("GameIcons")!);
        while(r.BaseStream.Position<r.BaseStream.Length){
            uint id=r.ReadUInt16();int w=r.ReadByte(),h=r.ReadByte();
            rows.Add(id,(w,h,r.ReadBytes(w*h*4)));
        }
    }
    public static BitmapSource? Face(uint id,bool full)
    {
        if(!rows.TryGetValue(id,out var row))return null;
        if(images.TryGetValue((id,full),out var cached))return cached;
        var bmp=BitmapSource.Create(row.width,full?row.height:44,96,96,PixelFormats.Bgra32,null,row.pixels,row.width*4);
        bmp.Freeze();
        if(images.Count>=128)images.Remove(images.Keys.First());
        return images[(id,full)]=bmp;
    }
}
