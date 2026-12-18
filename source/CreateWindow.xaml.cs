using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace DQMJoker3Pro;
public partial class MainWindow
{
    void NewClick(object sender,RoutedEventArgs e)
    {
        if(Model.Monsters.Count>=500){MessageBox.Show((Lang.English ? "No free slots in reserve." : "No hay plazas libres en la reserva."));return;}
        var dialog=new CreateWindow{Owner=this};
        if(dialog.ShowDialog()==true && dialog.Result is Draft draft)
            Attempt(()=>AddMonster(draft.Packet,create:true));
    }
}

public partial class CreateWindow:Window
{
    internal Draft? Result {get;private set;}
    readonly ComboBox[] kin=new ComboBox[6];
    readonly List<Species> catalog=Species.All.Values.OrderBy(x=>x.Name).ToList();
    bool busy=true;
    Breeding? selected;
    sealed record Choice(uint Id,string Label);
    public CreateWindow()
    {
        InitializeComponent(); Lang.Labels(this)();
        MaxHeight=SystemParameters.WorkArea.Height;
        MaxWidth=SystemParameters.WorkArea.Width;
        var options=catalog.Select(s=>new Choice(s.Id,s.Label)).Prepend(new Choice(0,(Lang.English ? "— Unregistered —" : "— Sin registrar —"))).ToArray();
        foreach(int start in new[]{0,3})
        {
            var pane=new StackPanel{Margin=start==0?new Thickness(0,0,6,0):new Thickness(6,0,0,0)};
            Branches.Children.Add(pane);
            for(int j=0;j<3;j++)
            {
                pane.Children.Add(new TextBlock{Text=j==0?(start==0?(Lang.English ? "Parent A" : "Progenitor A"):(Lang.English ? "Parent B" : "Progenitor B")):(Lang.English ? "Grandparent " : "Abuelo ")+(j+(start==0?0:2))});
                var box=kin[start+j]=new ComboBox{DisplayMemberPath="Label",SelectedValuePath="Id",ItemsSource=options,IsSynchronizedWithCurrentItem=false,SelectedIndex=0,MaxDropDownHeight=280};
                box.SelectionChanged+=Change;
                pane.Children.Add(box);
            }
            var suggest=new Button{Content=(Lang.English ? "Suggest grandparents" : "Sugerir abuelos")};
            suggest.Click+=(_,_)=>{
                var pair=Breeding.Grandparents(Value(start));
                if(pair[0]==0){MessageBox.Show((Lang.English ? "No two-parent recipe for this parent in the guide." : "No hay una receta de dos padres en la guía para este progenitor."));return;}
                kin[start+1].SelectedValue=pair[0];kin[start+2].SelectedValue=pair[1];
            };
            pane.Children.Add(suggest);
        }
        SizeChoice.ItemsSource=Monster.Forms();
        Tree.ItemsSource=Info.Instance().Skill.Where(x=>x.Value!=0).OrderBy(x=>x.Name).ToList();
        busy=false;
        Refresh();
        Search.Focus();
    }
    uint Value(int i)=>(uint)(kin[i].SelectedValue??0u);
    void Filter(object sender,TextChangedEventArgs e){if(!busy)Refresh();}
    void Refresh()
    {
        string q=Search.Text.Trim();
        var rows=catalog.Where(s=>q==""||s.Id.ToString()==q||CultureInfo.GetCultureInfo("es-ES").CompareInfo.IndexOf(s.SearchNames,q,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0).ToList();
        Candidates.ItemsSource=rows;
        Details.IsEnabled=rows.Count!=0;
        if(rows.Count!=0){Candidates.SelectedIndex=0;Candidates.ScrollIntoView(rows[0]);}
        else {Result=null;Commit.IsEnabled=false;Preview.Text=(Lang.English ? "No results." : "Sin resultados.");}
    }
    void Choose(object sender,SelectionChangedEventArgs e)
    {
        if(busy||Candidates.SelectedItem is not Species sp)return;
        busy=true;
        selected=Breeding.All[sp.Id];
        SizeChoice.SelectedValue=Profile.All[sp.Id].Traits[0];
        Nick.Text=Breeding.Short(sp.Id);
        Tree.SelectedValue=selected.Skill==0?null:selected.Skill;
        Recipes.ItemsSource=selected.Formulas.Select(f=>f.Label).Append((Lang.English ? "No pedigree · manual selection" : "Sin genealogía · selección manual")).ToArray();
        Recipes.SelectedIndex=0;
        busy=false;Fill();Details.ScrollToTop();
    }
    void RecipeChange(object sender,SelectionChangedEventArgs e){if(!busy)Fill();}
    void Refill(object sender,RoutedEventArgs e)=>Fill();
    void Fill()
    {
        if(selected==null)return;
        busy=true;
        int idx=Recipes.SelectedIndex;
        var line=selected.Suggest(idx<selected.Formulas.Length?idx:-1);
        for(int i=0;i<6;i++)kin[i].SelectedValue=line[i];
        busy=false;UpdateDraft();
    }
    void Change(object sender,RoutedEventArgs e){if(!busy)UpdateDraft();}
    void UpdateDraft()
    {
        Result=null;Commit.IsEnabled=false;
        if(selected==null||Candidates.SelectedItem==null)return;
        try{
            var plan=selected.PlanSized(Nick.Text,Enumerable.Range(0,6).Select(Value).ToArray(),(uint)(Tree.SelectedValue??0u),AdvancedDraft.IsChecked==true,(uint)(SizeChoice.SelectedValue??0u));
            Preview.Text=plan.Summary;
            Result=plan;Commit.IsEnabled=true;
        }catch(InvalidDataException ex){Preview.Text=ex.Message;}
    }
    void Create(object sender,RoutedEventArgs e)
    {
        UpdateDraft();
        if(Result!=null && MessageBox.Show(this,(Lang.English ? $"Add {Nick.Text} to the reserve and register the species?\n\n{Result.Summary}\n\nThe game may reject this monster and its offspring. The code is calculated when assigning the serial number. Test on a copy." : $"¿Añadir a {Nick.Text} a la reserva y registrar la especie?\n\n{Result.Summary}\n\nEl juego puede rechazar tanto al ejemplar como a sus crías. Se calculará el código al asignar la serie. Prueba primero en una copia."),(Lang.English ? "Confirm creation" : "Confirmar creación"),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)
            DialogResult=true;
    }
}
