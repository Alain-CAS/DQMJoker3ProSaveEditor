using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Globalization;
using System.IO;

namespace DQMJoker3Pro;

public partial class MainWindow
{
    private ViewModel Model => (ViewModel)DataContext;
    private void LoadedSave()
    {
        lastBatches.Clear();
        RecoveryOnly.IsChecked=false; StarsOnly.IsChecked=false; ExpOnly.IsChecked=false;
        DataContext = new ViewModel();
        RememberStats();
        BagSections.SelectedIndex=0;
        Title = (Lang.English ? $"DQM Joker 3 Professional · Save Editor 7.5.2 — {SaveData.Instance().CurrentPath}" : $"DQM Joker 3 Professional · Editor 7.5.2 — {SaveData.Instance().CurrentPath}");
        ActionSave.IsEnabled = ActionImport.IsEnabled = ActionExport.IsEnabled = EditorTabs.IsEnabled = true;
        Query.Clear();
        Category.SelectedIndex=0;
        Owned.IsChecked=Changed.IsChecked=false;
        var roster=System.Windows.Data.CollectionViewSource.GetDefaultView(Model.Monsters);
        using(roster.DeferRefresh())
        {
            roster.SortDescriptions.Add(new System.ComponentModel.SortDescription(nameof(Monster.Position),System.ComponentModel.ListSortDirection.Ascending));
            roster.GroupDescriptions.Add(new System.Windows.Data.PropertyGroupDescription(nameof(Monster.Squad)));
        }
        ListBoxMonster.SelectedIndex = Model.Monsters.Count>0 ? 0 : -1;
        EditorTabs.SelectedIndex=0;
        RefreshTab();
    }

    private void ChangeTab(object sender,SelectionChangedEventArgs e)
    {
        if(e.OriginalSource==EditorTabs && IsLoaded && EditorTabs.IsEnabled) RefreshTab();
    }

    private void RefreshTab()
    {
        if (GearTab.IsSelected) DrawGear();
        else if (DexTab.IsSelected) DrawDex();
        else if (ManualTab.IsSelected) DrawManual();
        else if (ReviewTab.IsSelected)
        {
            RefLabel.Text=SaveData.Instance().Baseline==null?(Lang.English ? "Reference · session start" : "Referencia · inicio de sesión"):(Lang.English ? "Reference · external backup" : "Referencia · copia externa");
            var rows=Model.Review().Where(f=>(StarsOnly.IsChecked!=true || f.Target.DoubleStar) && (ExpOnly.IsChecked!=true || (f.Target.DoubleStar && f.Target.Lv==120 && f.Target.NextExp!=0))).Where(f=>RecoveryOnly.IsChecked!=true||f.Target.NeedsCodeRecovery).OrderByDescending(f=>f.State==(Lang.English ? "High risk" : "Riesgo alto")).ThenByDescending(f=>f.Target.DoubleStar && f.Target.Lv==120 && f.Target.NextExp!=0).ToList();
            ReviewGrid.ItemsSource=rows;
            ReviewTitle.Text=(Lang.English ? $"{rows.Count} monsters · {rows.Count(f=>f.Target.DoubleStar)} ★★ · {rows.Count(f=>f.Notes.Length!=0)} warnings" : $"{rows.Count} monstruos · {rows.Count(f=>f.Target.DoubleStar)} ★★ · {rows.Count(f=>f.Notes.Length!=0)} avisos");
        }
        else if(BagTab.IsSelected) DrawBag();
        else Summary.Text=(Lang.English ? $"{Model.Monsters.Count} monsters   ·   {Model.Bag.Count(x=>x.Quantity>0)} distinct items   ·   {Model.Bag.Count(x=>x.Quantity!=x.Initial)} quantities changed" : $"{Model.Monsters.Count} monstruos   ·   {Model.Bag.Count(x=>x.Quantity>0)} objetos distintos   ·   {Model.Bag.Count(x=>x.Quantity!=x.Initial)} cantidades modificadas");
    }

    private void GoMonster(object sender, MouseButtonEventArgs e)
    {
        if (ReviewGrid.SelectedItem is not Finding f || e.OriginalSource is not DependencyObject source ||
            ItemsControl.ContainerFromElement(ReviewGrid,source) is not DataGridRow) return;
        MonsterTab.IsSelected=true;
        ListBoxMonster.SelectedItem=f.Target;
        ListBoxMonster.ScrollIntoView(f.Target);
    }

    private void FilterChanged(object sender,RoutedEventArgs e)
    {
        if (IsLoaded && BagTab.IsSelected) DrawBag();
    }
    readonly Dictionary<string,Batch> lastBatches=new();
    string? Section=>BagSections.SelectedIndex>0 ? new[]{"","Consumibles","Libros de habilidades","Materiales","Clave"}[BagSections.SelectedIndex] : null;
    void SwitchSection(object sender,SelectionChangedEventArgs e)
    {
        if(!IsLoaded || e.OriginalSource!=BagSections)return;
        Category.SelectedIndex=0;
        Query.Clear();
        Owned.IsChecked=Changed.IsChecked=false;
        DrawBag();
    }
    void BulkClick(object sender,RoutedEventArgs e)
    {
        if(Section is not string category)return;
        uint action=uint.Parse((string)((Button)sender).Tag);
        var batch=new Batch(Model.Bag,category,action);
        if(batch.Count==0){MessageBox.Show((Lang.English ? "No quantities to change." : "No hay cantidades que modificar."));return;}
        string task=action==1?(Lang.English ? "Add one per item up to its cap" : "Sumar una unidad por objeto hasta su tope"):(Lang.English ? $"Set each quantity to {action} up to its cap" : $"Fijar cada cantidad en {action} sin superar el tope de cada objeto");
        string warning=category=="Clave"?(Lang.English ? "\n\nWarning. These items may alter progress or block the story. Use a copy." : "\n\nAtención. Estos objetos pueden alterar el progreso o bloquear la historia. Usa una copia."):"";
        if(!Confirm((Lang.English ? $"{Lang.Text(category)} · {task}\nThis changes {batch.Count} quantities in this category, including hidden rows and items you do not own.{warning}\n\nContinue?" : $"{Lang.Text(category)} · {task}\nCambiarán {batch.Count} cantidades en esta categoría, incluidas las ocultas por filtros. Se incluyen objetos que aún no tienes.{warning}\n\n¿Continuar?")))return;
        batch.Apply();
        lastBatches[category]=batch;
        DrawBag();
    }
    void UndoBatch(object sender,RoutedEventArgs e)
    {
        if(Section is not string category || !lastBatches.Remove(category,out var batch))return;
        int restored=batch.Undo();
        DrawBag();
        if(restored<batch.Count)MessageBox.Show((Lang.English ? $"Kept {batch.Count-restored} subsequent changes." : $"Se conservaron {batch.Count-restored} cambios posteriores."));
    }
    private void DrawBag()
    {
        string query=Query.Text.Trim();
        var section=Section;
        Category.Visibility=section==null?Visibility.Visible:Visibility.Collapsed;
        BulkPanel.Visibility=section==null?Visibility.Collapsed:Visibility.Visible;
        UndoButton.IsEnabled=section!=null && lastBatches.ContainsKey(section);
        var category=section??(Category.SelectedIndex>0?new[]{"","Consumibles","Materiales","Libros de habilidades","Clave","Sistema"}[Category.SelectedIndex]:null);
        var compare=CultureInfo.GetCultureInfo("es-ES").CompareInfo;
        var rows=Model.Bag.Where(x=>x.Category is not ("Sellos" or "Accesorios") &&
            (category==null || x.Category==category) &&
            (Owned.IsChecked!=true || x.Quantity!=0) &&
            (Changed.IsChecked!=true || x.Quantity!=x.Initial) &&
            (query=="" || query==x.Id.ToString() || compare.IndexOf(x.Search,query,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0)).ToList();
        var prior=BagGrid.SelectedItem as Stock;
        BagGrid.ItemsSource=rows;
        if(prior!=null && rows.Contains(prior)) BagGrid.SelectedItem=prior;
        BagCount.Text=(Lang.English ? $"{rows.Count} results" : $"{rows.Count} resultados");
    }
    private void BagSelected(object sender,SelectionChangedEventArgs e)
    {
        Amount.Text=(BagGrid.SelectedItem as Stock)?.Quantity.ToString() ?? "";
    }
    private void SetAmount(object sender,RoutedEventArgs e)
    {
        if (BagGrid.SelectedItem is not Stock entry || !entry.Editable) return;
        if (!uint.TryParse(Amount.Text,out var count) || count>entry.Limit)
        { MessageBox.Show((Lang.English ? $"Enter a number between 0 and {entry.Limit}." : $"Introduce un número entre 0 y {entry.Limit}."));return; }
        if(entry.Category=="Clave" && entry.Quantity!=count && !Confirm((Lang.English ? $"Changing {entry.Name} may affect the story. Apply?" : $"Cambiar {entry.Name} puede afectar a la historia. ¿Aplicar el cambio?")))return;
        entry.Quantity=count;
        DrawBag();
    }
    private void ResetAmount(object sender,RoutedEventArgs e)
    {
        if(BagGrid.SelectedItem is not Stock entry) return;
        entry.Quantity=entry.Initial;
        DrawBag();
    }
    private void AmountKey(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.Enter){SetAmount(sender,e);e.Handled=true;}
    }
    private void CopySave(object sender,RoutedEventArgs e)
    {
        var sd=SaveData.Instance();
        string warning=PendingSizes();
        if(warning!="" && !Confirm(warning+(Lang.English?"Save a copy anyway?":"¿Guardar una copia de todas formas?")))return;
        var dlg=new SaveFileDialog {Title=(Lang.English ? "Save a copy of the game" : "Guardar una copia de la partida"), FileName=Path.GetFileName(sd.CurrentPath)+(Lang.English ? "_copy" : "_copia"), AddExtension=false};
        if(dlg.ShowDialog(this)!=true) return;
        if(string.Equals(Path.GetFullPath(dlg.FileName),Path.GetFullPath(sd.CurrentPath),StringComparison.OrdinalIgnoreCase))
        {MessageBox.Show((Lang.English ? "Choose a different destination." : "Selecciona un destino diferente al original."));return;}
        try
        {
            if(sd.SaveAs(dlg.FileName))
                MessageBox.Show((Lang.English ? "Copy saved. The original remains open." : "Copia guardada. Sigue abierta la partida original."),(Lang.English ? "Save a copy" : "Guardar una copia"));
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        {MessageBox.Show((Lang.English ? "Unable to write the copy. Check permissions and free space." : "No se pudo escribir la copia. Revisa los permisos y el espacio disponible."));}
    }
}
