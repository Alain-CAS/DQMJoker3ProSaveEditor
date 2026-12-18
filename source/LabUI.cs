using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Globalization;
using System.Windows.Media;

namespace DQMJoker3Pro;

public partial class MainWindow
{
    readonly PortraitConverter labPictures=new();
    StackPanel RelativeCard(uint id,string title,string sub,int width)
    {
        var card=new StackPanel{Margin=new Thickness(3),Background=Brushes.AliceBlue};
        void Line(string text,bool bold=false)=>card.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,Margin=new Thickness(3),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal});
        Line(title);
        if(id!=0)card.Children.Add(new Image{Width=width,Height=width,Source=labPictures.Convert(id,typeof(ImageSource),null!,CultureInfo.CurrentCulture) as ImageSource});
        Line(id==0?(Lang.English ? "Unregistered" : "Sin registrar"):Species.Resolve(id)?.Name??"ID "+id,true);
        if(sub!="")Line(sub);
        return card;
    }
    void PedigreeClick(object sender,RoutedEventArgs e)
    {
        if(Pick() is not Monster m)return;
        var p=PanelFor((Lang.English ? "Family tree" : "Árbol genealógico"),(Lang.English ? "Each column groups a parent with its two ancestors." : "Cada columna agrupa al progenitor con sus dos antepasados."));
        p.Children.Add(RelativeCard(m.Type.Value,m.Name,(Lang.English ? $"No. {m.Serial} · Level {m.Lv} · {m.PlusLabel}" : $"N.º {m.Serial} · Nivel {m.Lv} · {m.PlusLabel}"),84));
        var columns=new UniformGrid{Columns=2};p.Children.Add(columns);
        for(int i=0;i<2;i++){
            var side=new StackPanel{Margin=new Thickness(2)};
            columns.Children.Add(side);
            side.Children.Add(RelativeCard(m.Ancestor(i,0),(Lang.English ? "Parent " : "Progenitor ")+(i==0?"A":"B"),m.ParentName(i),70));
            var pair=new UniformGrid{Columns=2};side.Children.Add(pair);
            for(int j=1;j<=2;j++)pair.Children.Add(RelativeCard(m.Ancestor(i,j),(Lang.English ? "Grandparent " : "Abuelo ")+(i*2+j),"",58));
        }
        DialogFor(p);
    }
    static DataGrid ReportTable(int height,params (string title,string field,int width)[] columns)
    {
        var g=new DataGrid{IsReadOnly=true,AutoGenerateColumns=false,CanUserAddRows=false,HeadersVisibility=DataGridHeadersVisibility.Column,RowHeight=26,
            AlternatingRowBackground=Brushes.AliceBlue,GridLinesVisibility=DataGridGridLinesVisibility.Horizontal,HorizontalGridLinesBrush=Brushes.Gainsboro,Height=height,Margin=new Thickness(0,8,0,4)};
        foreach(var c in columns)g.Columns.Add(new DataGridTextColumn{Header=c.title,Binding=new Binding(c.field),Width=new DataGridLength(c.width,DataGridLengthUnitType.Star),CanUserSort=false});
        return g;
    }
    void DuoClick(object sender,RoutedEventArgs e)
    {
        var all=Model.Monsters.OrderBy(m=>m.Position).ToArray();
        if(all.Length<2){MessageBox.Show((Lang.English ? "Two monsters required." : "Se necesitan dos ejemplares."));return;}
        var p=PanelFor((Lang.English ? "Compare and simulate synthesis" : "Comparar y simular síntesis"),(Lang.English ? "Choose two monsters. Offspring estimates level 1 stats without consuming parents. Base values exclude seeds. ★★ requires advanced mode unlocked in game." : "Elige dos ejemplares. La columna Cría estima valores al nivel 1 sin consumir a los padres. Las bases excluyen simientes. ★★ requiere la modalidad avanzada desbloqueada en el juego."));
        ComboBox PickList(string label){
            Caption(p,label);
            var box=new ComboBox{ItemsSource=all.Select(Planner.Describe).ToArray(),Padding=new Thickness(5),IsSynchronizedWithCurrentItem=false};
            p.Children.Add(box);return box;
        }
        var a=PickList("A");var b=PickList("B");
        var g=ReportTable(299,((Lang.English ? "Attribute" : "Atributo"), "Label", 3),("A","First",2),("B","Second",2),((Lang.English ? "Offspring" : "Cría estimada"),"Result",3));
        p.Children.Add(g);
        var details=new TextBlock{TextWrapping=TextWrapping.Wrap,LineHeight=19};p.Children.Add(details);
        void Draw(){
            if(a.SelectedIndex<0||b.SelectedIndex<0)return;
            if(a.SelectedIndex==b.SelectedIndex){g.ItemsSource=null;details.Text=(Lang.English ? "Choose two different monsters." : "Elige dos ejemplares distintos.");return;}
            var left=all[a.SelectedIndex];var right=all[b.SelectedIndex];
            g.ItemsSource=Planner.Matrix(left,right);
            details.Text=Planner.Details(left,right);
        }
        a.SelectionChanged+=(_,_)=>Draw();b.SelectionChanged+=(_,_)=>Draw();
        a.SelectedIndex=Math.Max(0,Array.IndexOf(all,ListBoxMonster.SelectedItem as Monster));b.SelectedIndex=a.SelectedIndex==0?1:0;
        DialogFor(p);
    }
    void ReverseClick(object sender,RoutedEventArgs e)
    {
        var p=PanelFor((Lang.English ? "Find how to obtain a species" : "Buscar cómo obtener una especie"),(Lang.English ? "Search by Spanish or English name, family or ID. Checks party and reserve. Independent alternatives may reuse monsters from other branches." : "Busca por nombre español o inglés, familia o ID. Se consultan equipo y reserva. Cada alternativa es independiente y puede reutilizar ejemplares de otra rama."));
        var q=new TextBox{Padding=new Thickness(5)};p.Children.Add(q);
        var pick=new ComboBox{DisplayMemberPath="Label",Margin=new Thickness(0,7,0,8),Padding=new Thickness(6)};
        p.Children.Add(pick);
        var output=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Height=315,Padding=new Thickness(10)};
        p.Children.Add(output);
        var catalog=Species.All.Values.OrderBy(x=>x.Name).ToArray();
        pick.SelectionChanged+=(_,_)=>{
            output.Text=pick.SelectedItem is Species sp?Planner.Routes(sp.Id,Model.Monsters.ToArray()):(Lang.English ? "No matches." : "Sin coincidencias.");
            output.ScrollToHome();
        };
        void Filter(){
            var key=q.Text.Trim();
            pick.ItemsSource=catalog.Where(x=>CultureInfo.GetCultureInfo("es-ES").CompareInfo.IndexOf(x.Label+" "+x.SearchNames,key,CompareOptions.IgnoreNonSpace|CompareOptions.IgnoreCase)>=0)
                .OrderByDescending(x=>x.Id.ToString()==key).ToArray();
            pick.SelectedIndex=0;
        }
        q.TextChanged+=(_,_)=>Filter();Filter();
        if(ListBoxMonster.SelectedItem is Monster m && Species.All.TryGetValue(m.Type.Value,out var own))pick.SelectedItem=own;
        Caption(p,(Lang.English ? "Search covers up to three intermediate steps and two alternatives per missing species. Verify levels and pedigree in game. Some recipes may be missing." : "Se exploran hasta tres pasos intermedios y dos alternativas por especie pendiente. Comprueba los niveles y el linaje en el juego. La guía no cubre todos los cruces."));
        DialogFor(p);
    }
    void HistoryClick(object sender,RoutedEventArgs e)
    {
        var h=SaveData.Instance().History;
        var p=PanelFor((Lang.English ? "Session history" : "Historial de la sesión"),(Lang.English ? $"{h.Count} changes since opening or importing the save. Newest first. Batch operations may generate multiple entries." : $"{h.Count} cambios desde que se abrió o importó la partida. Los más recientes aparecen arriba. Las operaciones en bloque pueden generar varias filas."));
        var g=ReportTable(345,((Lang.English ? "Time" : "Hora"),"When",2),((Lang.English ? "Field" : "Campo"),"What",5),((Lang.English ? "Before" : "Antes"),"Was",4),((Lang.English ? "After" : "Después"),"Now",4));
        g.ItemsSource=h.AsEnumerable().Reverse().ToArray();p.Children.Add(g);
        var export=new Button{Content=(Lang.English ? "Export history as TXT" : "Exportar historial en TXT"),Padding=new Thickness(8),HorizontalAlignment=HorizontalAlignment.Left,IsEnabled=h.Count>0};
        export.Click+=(_,_)=>Attempt(()=>{
            var dlg=new SaveFileDialog{FileName=(Lang.English ? "History.txt" : "Historial.txt"),Filter=(Lang.English ? "Text\u007c*.txt" : "Texto|*.txt")};
            if(dlg.ShowDialog(Window.GetWindow(p))!=true)return;
            if(!dlg.FileName.EndsWith(".txt",StringComparison.OrdinalIgnoreCase)||string.Equals(Path.GetFullPath(dlg.FileName),Path.GetFullPath(SaveData.Instance().CurrentPath),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException((Lang.English ? "Choose a different TXT file." : "Elige otro archivo TXT."));
            File.WriteAllLines(dlg.FileName,h.Select(r=>$"{r.When}\t{r.What}\t{r.Was}\t{r.Now}").Prepend((Lang.English ? "Time\tField\tBefore\tAfter" : "Hora\tCampo\tAntes\tDespués")),System.Text.Encoding.UTF8);
        });
        p.Children.Add(export);DialogFor(p);
    }
    void CompareSaveClick(object sender,RoutedEventArgs e)
    {
        var dlg=new OpenFileDialog{Title=(Lang.English ? "Choose a copy of this save checked in game" : "Elige una copia de esta partida que hayas comprobado en el juego"),Filter=(Lang.English ? "Save files\u007c*.*" : "Partidas|*.*")};
        if(dlg.ShowDialog(this)!=true)return;
        Attempt(()=>{SaveData.Instance().CompareWith(dlg.FileName);RefreshTab();});
    }
    void ResetCompareClick(object sender,RoutedEventArgs e){SaveData.Instance().CompareWith("");RefreshTab();}
}

public partial class CreateWindow
{
    void FromSave(object sender,RoutedEventArgs e)
    {
        var dlg=new OpenFileDialog{Title=(Lang.English ? "Select a save with monsters verified in game" : "Selecciona una partida con ejemplares comprobados en el juego"),Filter=(Lang.English ? "Save files\u007c*.*" : "Partidas|*.*")};
        if(dlg.ShowDialog(this)!=true)return;
        try{
            var taken=Monster.Occupied();
            var unique=Specimen.Load(dlg.FileName).GroupBy(x=>x.Serial).Where(g=>g.Count()==1).Select(g=>g.Single()).ToArray();
            var rows=unique.Where(x=>!taken.Contains(x.Serial)&&Species.CanStore(x.Id)&&Specimen.Typical(x.Row)&&x.Row[42] is >0 and <=120).OrderBy(x=>x.Label).ToArray();
            if(rows.Length==0){MessageBox.Show(this,(Lang.English ? "No compatible monsters with an available serial. Existing monsters will keep their records and numbers." : "No hay ejemplares compatibles con una serie libre. No se sustituirán ni renumerarán los existentes."));return;}
            var panel=new DockPanel{Margin=new Thickness(16)};
            var win=new Window{Owner=this,Title=(Lang.English ? "Add a monster from another save" : "Añadir un ejemplar de otra copia"),Width=640,Height=480,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var note=new TextBlock{TextWrapping=TextWrapping.Wrap,Text=(Lang.English ? "Only monsters with an available original serial and recognisable data are shown. All 240 record bytes are kept. External accessories are excluded. Check in game." : "Solo se muestran ejemplares con una serie original libre y datos internos reconocibles. Se conservan los 240 bytes del registro. Los accesorios externos quedan fuera. Comprueba el resultado en el juego."),Margin=new Thickness(0,0,0,10)};
            DockPanel.SetDock(note,Dock.Top);panel.Children.Add(note);
            var ok=new Button{Content=(Lang.English ? "Add to reserve" : "Añadir a la reserva"),Padding=new Thickness(7),Margin=new Thickness(0,10,0,0)};
            DockPanel.SetDock(ok,Dock.Bottom);panel.Children.Add(ok);
            var list=new ListBox{ItemsSource=rows,DisplayMemberPath="Label",SelectedIndex=Array.FindIndex(rows,r=>r.Id==selected?.Id)};
            ok.IsEnabled=list.SelectedIndex>=0;
            list.SelectionChanged+=(_,_)=>ok.IsEnabled=list.SelectedIndex>=0;panel.Children.Add(list);
            list.Loaded+=(_,_)=>{if(list.SelectedItem!=null)list.ScrollIntoView(list.SelectedItem);};
            ok.Click+=(_,_)=>{if(list.SelectedItem is Specimen s && MessageBox.Show(win,(Lang.English ? "Add " : "¿Añadir ")+s.Label+"?",(Lang.English ? "Confirm" : "Confirmar"),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){
                Result=new Draft(s.Label,s.OriginalPacket());win.DialogResult=true;
            }};
            if(win.ShowDialog()==true)DialogResult=true;
        }catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException){MessageBox.Show(this,ex.Message);}
    }
}
