using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
namespace DQMJoker3Pro;

internal static class Lang
{
    public static bool English {get;set;}
    static readonly Lazy<Dictionary<string,string>> ui=new(()=>Profile.Read("UIEnglish").ToDictionary(r=>r[0],r=>r[1]));
    static readonly Lazy<Dictionary<string,string>> names=new(()=>Profile.Read("NamesEnglish").ToDictionary(r=>r[0],r=>r[1]));
    public static string Text(string es)=>English?ui.Value.GetValueOrDefault(es,es):es;
    public static string Name(string key,string es)=>English?names.Value.GetValueOrDefault(key,es):es;
    static string Setting=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DQMJoker3Pro","language.txt");
    public static void Load(){
        try{English=File.ReadAllText(Setting).Trim()=="en";}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public static void Save(){
        try{Directory.CreateDirectory(Path.GetDirectoryName(Setting)!);File.WriteAllText(Setting,English?"en":"es");}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){
            MessageBox.Show(English?"Language changed for this session only.":"El idioma solo se ha cambiado para esta sesión.");
        }
    }
    // Cache only static interface strings. Never translate editable data or replace a binding.
    internal static Action Labels(Window window){
        var actions=new List<Action>();
        void Add(DependencyObject d,DependencyProperty p){
            if(!BindingOperations.IsDataBound(d,p) && d.GetValue(p) is string s && ui.Value.ContainsKey(s))
                actions.Add(()=>d.SetCurrentValue(p,Text(s)));
        }
        void Visit(DependencyObject d){
            if(d is FrameworkElement){
                Add(d,FrameworkElement.ToolTipProperty);
                if(d is TextBlock)Add(d,TextBlock.TextProperty);
                if(d is HeaderedItemsControl)Add(d,HeaderedItemsControl.HeaderProperty);
                if(d is HeaderedContentControl)Add(d,HeaderedContentControl.HeaderProperty);
                if(d is ContentControl)Add(d,ContentControl.ContentProperty);
                if(d is DataGrid grid)foreach(var c in grid.Columns)Add(c,DataGridColumn.HeaderProperty);
                if(d is ItemsControl ic && ic.ItemsSource!=null)return;
                foreach(var ch in LogicalTreeHelper.GetChildren(d).OfType<DependencyObject>().ToList())Visit(ch);
            }
        }
        Visit(window);
        Add(window,Window.TitleProperty);
        return ()=>actions.ForEach(a=>a());
    }
}

public partial class MainWindow
{
    void InstallLanguage(){
        Lang.Load();
        var apply=Lang.Labels(this);
        var menu=((DockPanel)Content).Children.OfType<Menu>().First();
        var language=new MenuItem();
        var es=new MenuItem{Header="Español",IsCheckable=true};
        var en=new MenuItem{Header="English",IsCheckable=true};
        language.Items.Add(es);language.Items.Add(en);menu.Items.Add(language);
        foreach(var c in BagGrid.Columns.OfType<DataGridTextColumn>())
            if(c.Binding is Binding b && b.Path.Path=="Category")c.Binding=new Binding(nameof(Stock.CategoryLabel));
        void SetLanguage(bool english,bool remember){
            es.IsChecked=!english;en.IsChecked=english;
            language.Header=english?"Language":"Idioma";
            if(remember && Lang.English==english)return;
            Lang.English=english;
            apply();
            string title=english?"DQM Joker 3 Professional · Save Editor 7.5.2":"DQM Joker 3 Professional · Editor 7.5.2";
            Title=title+(EditorTabs.IsEnabled?" — "+SaveData.Instance().CurrentPath:"");
            if(EditorTabs.IsEnabled){
                var selected=ListBoxMonster.SelectedItem;
                ListBoxMonster.SelectedIndex=-1;
                ListBoxMonster.Items.Refresh();
                ListBoxMonster.SelectedItem=selected;
                if(selected!=null)ListBoxMonster.ScrollIntoView(selected);
                RefreshTab();
            }
            if(remember)Lang.Save();
        }
        es.Click+=(_,_)=>SetLanguage(false,true);
        en.Click+=(_,_)=>SetLanguage(true,true);
        SetLanguage(Lang.English,false);
    }
}
