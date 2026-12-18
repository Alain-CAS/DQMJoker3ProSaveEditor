using System.Windows;
using System.Windows.Controls;
using System.Globalization;
namespace DQMJoker3Pro;

public partial class MainWindow
{
    void PreviewNatural(object sender,RoutedEventArgs e)
    {
        if(Pick() is not Monster m)return;
        var ids=m.Restoration();
        if(ids.Length!=9)
        {
            MessageBox.Show(m.Type.Value switch {
                _=>(Lang.English ? "No confirmed combination for this species, size and synthesis. No changes made." : "No hay una combinación confirmada para esta especie, tamaño y síntesis. No se ha modificado nada.")});return;
        }
        var current=m.TraitIds;
        if(current.SequenceEqual(ids)){MessageBox.Show((Lang.English ? "This monster already has these traits." : "El ejemplar ya tiene estos rasgos."));return;}
        var pane=PanelFor((Lang.English ? "Restore traits · " : "Restaurar rasgos · ")+m.Name,(Lang.English ? $"{m.Reference!.Id} · {m.PlusLabel} · Keeps current size, skill tree and stats. Replaces custom traits and clears unused slots." : $"{m.Reference!.Id} · {m.PlusLabel} · Se conserva el tamaño actual. Se reemplazan los rasgos personalizados y se vacían las posiciones sobrantes. El árbol de habilidades y las estadísticas se conservan."));
        var preview=new DataGrid{AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,HeadersVisibility=DataGridHeadersVisibility.Column,Margin=new Thickness(0,12,0,0),RowHeight=30};
        foreach(var (label,path,width) in new[]{((Lang.English ? "Row" : "Fila"),"Slot",48),((Lang.English ? "Current" : "Ahora"),"Old",245),((Lang.English ? "After" : "Después"),"New",245),((Lang.English ? "Cost" : "Coste"),"Price",70)})
            preview.Columns.Add(new DataGridTextColumn{Header=label,Binding=new System.Windows.Data.Binding(path),Width=width});
        preview.ItemsSource=ids.Select((v,i)=>new{Slot=i+1,Old=Profile.Name(current[i]),New=Profile.Name(v),Price=Profile.Price(v)}).ToList();
        pane.Children.Add(preview);
        var b=Budget.For(ids,m.Plus);
        Caption(pane,b.Summary+"\n"+b.Advice+(Lang.English ? "\nReview the result and save a copy before testing in game." : "\nRevisa el resultado y guarda una copia antes de probarlo en el juego."));
        DialogFor(pane,m.RestoreNatural);
    }
    void ManualFilter(object sender,RoutedEventArgs e)
    {
        if(IsLoaded && ManualTab.IsSelected) DrawManual();
    }
    void DrawManual()
    {
        string q=ManualSearch.Text.Trim();
        var group=(ManualGroup.SelectedItem as ComboBoxItem)?.Content?.ToString();
        var compare=CultureInfo.GetCultureInfo("es-ES").CompareInfo;
        var result=Profile.Book.Where(t=>(ManualGroup.SelectedIndex<=0||t.Group==group)
            && (q==""||compare.IndexOf(t.Search,q,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0)).ToList();
        ManualCount.Text=(Lang.English ? $"{result.Count} entries" : $"{result.Count} entradas");
        ManualGrid.ItemsSource=result;
        if(result.Count>0){ManualGrid.SelectedIndex=0;ManualGrid.ScrollIntoView(result[0]);}
    }
}
