using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;
namespace DQMJoker3Pro;

public sealed class PortraitConverter : IValueConverter
{
    readonly Dictionary<uint,BitmapSource> cache=new();
    public object? Convert(object value, Type type, object parameter, CultureInfo culture)
    {
        if(value is not uint id || Species.Resolve(id) is not Species sp)return null;
        if(parameter is string mode && GameIcons.Face(sp.Id,mode=="Strip") is {} icon)return icon;
        if(cache.TryGetValue(sp.Picture,out var cached))return cached;
        using var stream=typeof(Species).Assembly.GetManifestResourceStream($"Portraits.{sp.Picture}.jpg");
        if(stream==null)return null;
        var image=new BitmapImage();
        image.BeginInit();
        image.CacheOption=BitmapCacheOption.OnLoad;

        image.StreamSource=stream;
        image.EndInit();
        image.Freeze();
        if(cache.Count>=96)cache.Remove(cache.Keys.First());
        BitmapSource face=image;
        if(image.PixelHeight>image.PixelWidth*1.5)
        {
            face=new CroppedBitmap(image,new System.Windows.Int32Rect(0,0,image.PixelWidth,image.PixelWidth));
            face.Freeze();
        }
        return cache[sp.Picture]=face;
    }
    public object ConvertBack(object value, Type type, object parameter, CultureInfo culture)=>throw new NotSupportedException();
}
