using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Automation;

namespace DQMJoker3Pro;

internal sealed record StatMeter(string State,string Label,string Hint)
{
    public static StatMeter From(Ceiling? row){
        if(row==null || row.Actual<=0)
            return new("Unknown","?  —",(Lang.English ? "No reliable cap for this species and trait combination." : "No hay un máximo fiable para esta especie y combinación de rasgos."));
        var title=(Lang.English ? $"{row.Stat} · {row.Current} of {row.Actual} (estimated cap)" : $"{row.Stat} · {row.Current} de {row.Actual} (máximo estimado)");
        if(row.Current<=row.Actual)
            return new("Within",$"✓  {row.Actual}",title+(Lang.English ? "\nWithin the estimated cap for this stat. Other data also affect eligibility." : "\nDentro del límite estimado para este atributo. La validez del monstruo también depende de otros datos."));
        return new("Over",$"!  {row.Actual}",title+(Lang.English ? $"\n{row.Current-row.Actual} points over the estimated cap. You can save and use this monster. Exceeding the actual cap will flag the monster and its offspring as invalid. Recalculating the code cannot prevent this." : $"\nSuperas el límite estimado en {row.Current-row.Actual} puntos. Puedes guardar y usar el monstruo en el juego. Si superas el máximo real, el juego marcará como inválidos tanto al monstruo como a las crías que obtengas al fusionarlo. El recálculo del código no evita este aviso."));
    }
}

internal partial class Monster
{
    public StatMeter[] StatMeters {
        get {
            var rows=Limits();
            return Enumerable.Range(0,6).Select(i=>StatMeter.From(rows.ElementAtOrDefault(i))).ToArray();
        }
    }
}

public partial class MainWindow
{
    void InstallStatMeters(){
        var grid=(Grid)PlusBox.Parent;
        string[] fields=[nameof(Monster.MaxHP),nameof(Monster.MaxMP),nameof(Monster.Offense),nameof(Monster.Defense),nameof(Monster.Speed),nameof(Monster.Wise)];
        foreach(var box in grid.Children.OfType<TextBox>().ToArray()){
            var path=box.GetBindingExpression(TextBox.TextProperty)?.ParentBinding.Path.Path;
            int index=Array.FindIndex(fields,x=>path=="SelectedItem."+x);
            if(index<0)continue;
            var text=new TextBlock {FontWeight=FontWeights.SemiBold, FontSize=12,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            var tip=new TextBlock {MaxWidth=335,TextWrapping=TextWrapping.Wrap,FontSize=13};
            var meter=new Border {Width=66,CornerRadius=new CornerRadius(4),Margin=new Thickness(0,2,0,2),HorizontalAlignment=HorizontalAlignment.Right,Child=text,ToolTip=tip,Cursor=System.Windows.Input.Cursors.Help};
            ToolTipService.SetInitialShowDelay(meter,180);
            ToolTipService.SetShowDuration(meter,30000);
            Grid.SetRow(meter,Grid.GetRow(box));Grid.SetColumn(meter,Grid.GetColumn(box));
            var m=box.Margin;box.Margin=new Thickness(m.Left,m.Top,m.Right+72,m.Bottom);
            void Paint(){
                if(meter.DataContext is not StatMeter info){meter.Visibility=Visibility.Hidden;return;}
                meter.Visibility=Visibility.Visible;
                if(!uint.TryParse(box.Text,out var n) || n>9999 || (index==0 && n==0))
                    info=new("Unknown","?  —",index==0?(Lang.English ? "Enter a number from 1 to 9999." : "Escribe un número entre 1 y 9999."):(Lang.English ? "Enter a number from 0 to 9999." : "Escribe un número entre 0 y 9999."));
                text.Text=info.Label;tip.Text=info.Hint;
                AutomationProperties.SetName(meter,info.Hint);
                meter.Background=info.State switch{"Over"=>Brushes.Firebrick,"Within"=>Brushes.SeaGreen,_=>Brushes.SlateGray};
                text.Foreground=Brushes.White;
            }
            meter.DataContextChanged+=(_,_)=>Paint();
            box.TextChanged+=(_,_)=>Paint();
            meter.SetBinding(DataContextProperty,new Binding($"SelectedItem.StatMeters[{index}]"){Source=ListBoxMonster,Mode=BindingMode.OneWay});
            grid.Children.Add(meter);Paint();
        }
    }
}
