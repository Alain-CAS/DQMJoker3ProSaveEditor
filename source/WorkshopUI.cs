using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using System.IO;
using System.Globalization;

namespace DQMJoker3Pro;

public partial class MainWindow
{
    static bool Confirm(string message)=>MessageBox.Show(message,(Lang.English ? "Confirm" : "Confirmar"),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    static void Attempt(Action operation)
    {
        try{operation();}
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        { MessageBox.Show(ex.Message,(Lang.English ? "Operation failed" : "No se pudo completar la operación")); }
    }
    Monster? Pick()
    {
        if(ListBoxMonster.SelectedItem is Monster m)return m;
        MessageBox.Show((Lang.English ? "Select a monster." : "Selecciona un monstruo."));return null;
    }
    private void CloneClick(object sender,RoutedEventArgs e)
    {
        if(Pick() is not Monster m)return;
        Attempt(()=>{
            var packet=m.SeriesCopy();
            uint serial=Monster.PacketSerial(packet);
            if(Confirm((Lang.English ? $"Clone {m.Name} to reserve?\n\nSerial {m.Serial} → {serial}\nInternal code {Monster.StoredCode(packet[12..248]):X8}\n\nOnly the serial is adjusted. Errors may carry over. Check the clone in game before synthesis." : $"¿Clonar a {m.Name} en la reserva?\n\nSerie {m.Serial} → {serial}\nCódigo interno {Monster.StoredCode(packet[12..248]):X8}\n\nEl cálculo experimental solo ajusta la serie. Puede conservar errores del original. Comprueba la copia en el juego antes de usarla en síntesis.")))
                AddMonster(packet,true);
        });
    }
    void AddMonster(byte[] data,bool experimental=false,bool create=false)
    {
        var clone=create?Monster.InsertNew(data):Monster.Insert(data);
        if(experimental)SaveData.Instance().Preserved.Remove(clone.Serial);
        Model.Monsters.Add(clone);
        ListBoxMonster.SelectedItem=clone;
        ListBoxMonster.ScrollIntoView(clone);
    }
    private void OutClick(object sender,RoutedEventArgs e)
    {
        if(Pick() is not Monster m)return;
        var dialog=new SaveFileDialog{FileName=(Lang.English ? $"Monster_{m.Type.Value}_{m.Serial}" : $"Monstruo_{m.Type.Value}_{m.Serial}"),DefaultExt=".j3mon",Filter=(Lang.English ? "Joker 3 Pro monster\u007c*.j3mon" : "Monstruo de Joker 3 Pro|*.j3mon")};
        if(dialog.ShowDialog(this)!=true)return;
        Attempt(()=>{
            if(!dialog.FileName.EndsWith(".j3mon",StringComparison.OrdinalIgnoreCase) || string.Equals(Path.GetFullPath(dialog.FileName),Path.GetFullPath(SaveData.Instance().CurrentPath),StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException((Lang.English ? "Choose a separate .j3mon file." : "Usa un archivo .j3mon distinto de la partida."));
            File.WriteAllBytes(dialog.FileName,m.ExportWithSerial());
        });
    }
    private void InClick(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFileDialog{Filter=(Lang.English ? "Joker 3 Pro monster\u007c*.j3mon" : "Monstruo de Joker 3 Pro|*.j3mon")};
        if(dialog.ShowDialog(this)!=true)return;
        Attempt(()=>{
            if(new FileInfo(dialog.FileName).Length is not (276 or 280)) throw new InvalidDataException((Lang.English ? "Incorrect size." : "Tamaño incorrecto."));
            var data=File.ReadAllBytes(dialog.FileName);
            uint serial=Monster.PacketSerial(data);
            uint id=BitConverter.ToUInt16(data,serial==0?32:36);
            string caution=serial==0?(Lang.English ? "Legacy file without serial. The game may reject it. Export it again from the original save." : "Archivo antiguo sin serie. El juego puede rechazarlo. Es preferible volver a exportarlo desde su partida de origen."):(Lang.English ? "Keep serial " : "Se mantendrá la serie ")+serial+(Lang.English ? ". Check the result in game." : ". Comprueba el resultado en el juego.");
            if(Confirm((Lang.English ? $"Add {Species.Resolve(id)?.Name ?? (Lang.English ? "this species" : "esta especie")} to the reserve and register it in the collection? " : $"¿Añadir {Species.Resolve(id)?.Name ?? (Lang.English ? "this species" : "esta especie")} a la reserva y registrarla en la colección? ")+caution))AddMonster(data);
        });
    }
    private void FamilyClick(object sender,RoutedEventArgs e)
    {
        if(Pick() is not Monster m)return;
        var pane=PanelFor((Lang.English ? "Pedigree · " : "Genealogía · ")+m.Name,(Lang.English ? "Each column represents a branch. Changing a parent species keeps its nickname. Levels and synthesis remain unchanged." : "Cada columna representa una rama. Cambiar la especie de un progenitor conserva su apodo hasta que lo edites. No se recalculan niveles ni síntesis."));
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        pane.Children.Add(grid);
        var boxes=new ComboBox[6];var names=new TextBox[2];
        var source=Species.All.Values.Select(s=>new NameValueInfoProxy(s.Id,s.Label)).OrderBy(x=>x.Name).ToList();
        source.Insert(0,new(0,(Lang.English ? "— Unregistered —" : "— Sin registrar —")));
        for(int i=0;i<2;i++)
        {
            var col=new StackPanel{Margin=new Thickness(5)};
            grid.Children.Add(col);
            for(int j=0;j<3;j++)
            {
                var id=m.Ancestor(i,j);
                if(!source.Any(x=>x.Id==id))source.Add(new(id,$"ID {id}"));
                Caption(col,j==0?(Lang.English ? $"Parent {i+1}" : $"Progenitor {i+1}"):(Lang.English ? $"Grandparent {j}" : $"Abuelo {j}"));
                var box=new ComboBox{ItemsSource=source.ToArray(),DisplayMemberPath="Name",SelectedValuePath="Id",SelectedValue=id,Padding=new Thickness(6),MaxDropDownHeight=330};
                boxes[i*3+j]=box;col.Children.Add(box);
                if(j==0)
                {
                    Caption(col,(Lang.English ? "Nickname" : "Apodo"));
                    names[i]=new TextBox{Text=m.ParentName(i),MaxLength=11,Padding=new Thickness(6)};
                    col.Children.Add(names[i]);
                }
            }
        }
        DialogFor(pane,()=>m.WriteFamily(boxes.Select(x=>(uint)(x.SelectedValue??0u)).ToArray(),names.Select(x=>x.Text).ToArray()));
    }
    sealed record NameValueInfoProxy(uint Id,string Name);
    static void Caption(StackPanel p,string t)=>p.Children.Add(new TextBlock{Text=t,Margin=new Thickness(0,10,0,5),TextWrapping=TextWrapping.Wrap});
    static StackPanel PanelFor(string title,string text)
    {
        var p=new StackPanel{Margin=new Thickness(20)};
        p.Children.Add(new TextBlock{Text=title,FontSize=21,FontWeight=FontWeights.SemiBold});
        Caption(p,text);
        return p;
    }
    void DialogFor(StackPanel p,Action? apply=null)
    {
        var win=new Window{Owner=this,Title="Joker 3 Professional",Width=720,SizeToContent=SizeToContent.Height,MaxHeight=SystemParameters.WorkArea.Height*0.94,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
        var bar=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};
        p.Children.Add(bar);
        var cancel=new Button{Content=apply==null?(Lang.English ? "Close" : "Cerrar"):(Lang.English ? "Cancel" : "Cancelar"),IsCancel=true,Padding=new Thickness(14,6,14,6)};
        bar.Children.Add(cancel);
        if(apply!=null)
        {
            var ok=new Button{Content=(Lang.English ? "Apply" : "Aplicar"),Padding=new Thickness(18,6,18,6),Margin=new Thickness(10,0,0,0)};
            ok.Click+=(_,_)=>Attempt(()=>{apply();win.Close();});
            bar.Children.Add(ok);
        }
        win.ShowDialog();
    }
    private void StatsClick(object sender,RoutedEventArgs e)
    {
        if(Pick() is not Monster m)return;
        var sp=Species.Resolve(m.Type.Value);
        var pane=PanelFor((Lang.English ? "Growth limits · " : "Límites de crecimiento · ")+m.Name,(Lang.English ? $"{sp?.Name}   ·   Base rank {sp?.Rank}   ·   Synthesis {m.PlusLabel}   ·   Level {m.Lv}" : $"{sp?.Name}   ·   Rango base {sp?.Rank}   ·   Síntesis {m.PlusLabel}   ·   Nivel {m.Lv}"));
        Caption(pane,m.ExperienceText());
        var rows=m.Limits();
        if(rows.Count==0)Caption(pane,(Lang.English ? "No reliable estimate for this species or trait combination." : "Sin cálculo fiable para esta especie o combinación de rasgos."));
        else
        {
            var table=new DataGrid{IsReadOnly=true,AutoGenerateColumns=false,CanUserAddRows=false,HeadersVisibility=DataGridHeadersVisibility.Column,RowHeight=34,Margin=new Thickness(0,10,0,10)};
            foreach(var pair in new[]{((Lang.English ? "Attribute" : "Atributo"),"Stat"),((Lang.English ? "Saved" : "Partida"),"Current"),("Base","Base"),((Lang.English ? "Current" : "Actual"),"Actual"),("+100","Full"),("★★","Advanced")})
                table.Columns.Add(new DataGridTextColumn{Header=pair.Item1,Binding=new System.Windows.Data.Binding(pair.Item2),Width=new DataGridLength(1,DataGridLengthUnitType.Star)});
            table.ItemsSource=rows;pane.Children.Add(table);
            Caption(pane,(Lang.English ? "Saved shows stored stats. Base is the species reference. Current estimates maximum growth from synthesis, size and traits, excluding external bonuses. This is independent of current level." : "Partida muestra los atributos guardados. Base es la referencia de la especie. El límite actual estima el máximo de crecimiento según síntesis, tamaño y rasgos, sin bonificaciones externas. No es el valor esperado al nivel actual."));
            Caption(pane,(Lang.English ? "+100 and ★★ simulate the same traits at each stage. ★★ supports level 120. Simulation leaves your save unchanged." : "+100 y ★★ simulan los mismos rasgos en cada etapa. ★★ prevé hasta nivel 120. La simulación no cambia la partida."));
            var over=rows.Where(x=>x.Current>x.Actual).Select(x=>x.Stat).ToList();
            if(over.Count>0)Caption(pane,(Lang.English ? "Above estimated cap · " : "Sobre el límite estimado · ")+string.Join(", ",over)+(Lang.English ? ". Check bonuses." : ". Revisa las bonificaciones."));
        }
        DialogFor(pane);
    }
    private void DexFilter(object sender,RoutedEventArgs e)
    {
        if(IsLoaded && DexTab.IsSelected) DrawDex();
    }
    void ShowCard(object sender,RoutedEventArgs e)
    {
        if(Pick() is not Monster m)return;
        var entry=Species.Resolve(m.Type.Value);
        if(entry==null){MessageBox.Show((Lang.English ? "No entry for this ID." : "No hay ficha para este ID."));return;}
        DexQuery.Clear();
        DexStatus.SelectedIndex=0;
        DexTab.IsSelected=true;
        DexGrid.SelectedItem=entry;
        DexGrid.ScrollIntoView(entry);
    }
    void DrawDex()
    {
        var owned=Model.Monsters.Select(m=>Species.Resolve(m.Type.Value)?.Id??m.Type.Value).ToHashSet();
        var compare=CultureInfo.GetCultureInfo("es-ES").CompareInfo;
        string q=DexQuery.Text.Trim();
        var entries=Species.All.Values.OrderBy(x=>x.Number).ToList();
        var filtered=entries.Where(x=>(DexStatus.SelectedIndex switch{1=>x.Owned,2=>!x.Owned && !x.AlternativeOnly,3=>owned.Contains(x.Id),4=>x.AlternativeOnly,_=>true})
            && (q.Length==0 || x.Id.ToString()==q || x.Aliases.Any(a=>a.ToString()==q) || compare.IndexOf(x.SearchNames+" "+Profile.All[x.Id].English+" "+x.Extended,q,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0)).ToList();
        DexCount.Text=(Lang.English ? $"{entries.Count(x=>x.Owned)} of {entries.Count} primary entries · {entries.Count(x=>x.AlternativeOnly)} alternate ID only · {filtered.Count} results" : $"{entries.Count(x=>x.Owned)} de {entries.Count} principales · {entries.Count(x=>x.AlternativeOnly)} solo con ID alternativo · {filtered.Count} resultados");
        DexGrid.ItemsSource=filtered;
    }
    private void DexUpdate(object sender,RoutedEventArgs e)
    {
        bool on=((Button)sender).Tag as string=="yes";
        var selected=DexGrid.SelectedItems.Cast<Species>().Where(x=>x.Owned!=on).ToArray();
        if(selected.Length==0){MessageBox.Show((Lang.English ? "Select rows to change." : "Selecciona filas cuyo estado quieras cambiar."));return;}
        if(!on && selected.Any(x=>Model.Monsters.Any(m=>Species.Resolve(m.Type.Value)==x)))
        {MessageBox.Show((Lang.English ? "Species in your save will keep their flags." : "La selección contiene especies presentes en la partida. Se conservan sus marcas."));return;}
        if(!Confirm((selected.Any(x=>x.AlternativeOnly)?(Lang.English ? "Only the primary flag will change.\n" : "Se modificará la marca principal. La alternativa se conserva.\n"):"")+(Lang.English ? $"{(on?(Lang.English ? "Register" : "Registrar"):(Lang.English ? "Unregister" : "Desmarcar"))} {selected.Length} species in the collection?" : $"¿{(on?(Lang.English ? "Register" : "Registrar"):(Lang.English ? "Unregister" : "Desmarcar"))} {selected.Length} especies en la colección?")))return;
        foreach(var x in selected)x.Register(on);
        DrawDex();
    }
    private void EncounterUpdate(object sender,RoutedEventArgs e)
    {
        var selected=DexGrid.SelectedItems.Cast<Species>().ToArray();
        if(selected.Length==0){MessageBox.Show((Lang.English ? "Select at least one species." : "Selecciona al menos una especie."));return;}
        var pane=PanelFor((Lang.English ? "Encounters · Experimental" : "Encuentros · Experimental"),(Lang.English ? $"{selected.Length} species selected. The second flag also appears on story enemies. It may indicate victory instead of a sighting. Test on a copy." : $"Selección de {selected.Length} especies. La segunda marca aparece también en enemigos de historia. Podría indicar victoria en vez de avistamiento. Prueba los cambios en una copia."));
        var action=new ComboBox{ItemsSource=new string[]{(Lang.English ? "Mark encounter" : "Marcar encuentro"),(Lang.English ? "Clear encounter" : "Quitar marca de encuentro")},Padding=new Thickness(6)};
        pane.Children.Add(action);
        DialogFor(pane,()=>{
            if(action.SelectedIndex<0)throw new InvalidDataException((Lang.English ? "Choose an action." : "Elige la acción."));
            foreach(var x in selected)x.SetEncounter(action.SelectedIndex==0);
            DrawDex();
        });
    }
    private void GearAuditClick(object sender,RoutedEventArgs e)
    {
        var audit=GearAudit.Run();
        bool en=Lang.English;
        var panel=PanelFor(en?"Equipment check":"Comprobación de equipo",
            audit.Summary+"\n"+(en?"Local checks only. Shared items and differing copies are warnings. This report does not edit the save or certify online eligibility.":"Revisión local. Las piezas compartidas o distintas de la bolsa generan avisos. Consultar este informe no modifica la partida ni certifica la validez online."));
        var tabs=new TabControl();
        void Add(string name,string[] lines){
            var box=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Height=Math.Min(365,SystemParameters.WorkArea.Height*0.46),
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(10),Text=lines.Length==0?(en?"No entries":"Sin registros"):string.Join("\n\n",lines)};
            tabs.Items.Add(new TabItem{Header=$"{name} ({lines.Length})",Content=box});
        }
        Add(en?"Errors":"Errores",audit.Errors);
        Add(en?"Warnings":"Avisos",audit.Warnings);
        Add(en?"Accessories":"Accesorios",audit.Accessories);
        Add(en?"Seals":"Sellos",audit.Seals);
        Add(en?"Equipped":"Equipados",audit.Equipped);
        tabs.SelectedIndex=audit.Errors.Length>0?0:audit.Warnings.Length>0?1:2;
        panel.Children.Add(tabs);
        int count=GearAudit.RepairLegacy(false);
        if(count>0){
            Caption(panel,en?$"{count} records match the 7.5 error pattern. Apply to recalculate only their equipment codes. Save a separate copy.":$"{count} registros coinciden con el fallo de la versión 7.5. Pulsa Aplicar para recalcular solo esos códigos de equipo. Guarda una copia aparte.");
            DialogFor(panel,()=>{GearAudit.RepairLegacy(true);DrawGear();});
        }else DialogFor(panel);
    }
    void DrawGear()
    {
        var list=Gear.Inventory();
        var seals=Gear.Seals();
        GearGrid.ItemsSource=list;
        var audit=GearAudit.Run();
        GearStatus.Text=audit.Summary;
        GearStatus.Foreground=audit.Errors.Length>0?System.Windows.Media.Brushes.Firebrick:audit.Warnings.Length>0?System.Windows.Media.Brushes.DarkGoldenrod:System.Windows.Media.Brushes.DarkGreen;
        GearTitle.Text=(Lang.English ? $"{list.Count} accessories   ·   {seals.Count(x=>x.Owner==0)} free seals of {seals.Count}" : $"{list.Count} accesorios   ·   {seals.Count(x=>x.Owner==0)} sellos libres de {seals.Count}");
    }
    private void GearClick(object sender,RoutedEventArgs e)
    {
        if(GearGrid.SelectedItem is not Gear g){MessageBox.Show((Lang.English ? "Select an accessory." : "Selecciona un accesorio."));return;}
        Attempt(()=>{
            var assigned=g.Assigned();
            var users=GearAudit.Wearers(g.Serial).ToArray();
            var pane=PanelFor((Lang.English ? $"Accessory #{g.Serial} · {g.Name}" : $"Accesorio #{g.Serial} · {g.Name}"),(Lang.English ? "Choose an accessory and seals. The slot count and ID stay the same. Removed seals return to the free list." : "Elige la pieza y sus sellos. Se mantienen el número de ranuras y el identificador de esta pieza. Un sello retirado vuelve a la lista de sellos libres."));
            Caption(pane,(Lang.English ? "Accessory type" : "Tipo de accesorio"));
            if(users.Length>0)Caption(pane,(Lang.English?"Applying changes also updates the equipped copies on ":"Al aplicar se actualizarán también las copias equipadas de ")+string.Join(", ",users.Select(w=>w.Label)));
            var type=new ComboBox{ItemsSource=Info.Instance().Item.Where(x=>x.Value>=195 && x.Value<=288).ToArray(),SelectedValuePath="Value",DisplayMemberPath="Name",SelectedValue=g.Kind,Padding=new Thickness(5)};
            pane.Children.Add(type);
            var options=Gear.Seals().Where(x=>x.Owner==0||x.Owner==g.Serial).OrderBy(x=>x.Name).Prepend(new Seal(0,0,0,0)).ToArray();
            var boxes=new ComboBox[3];
            for(int i=0;i<3;i++)
            {
                Caption(pane,i<g.Slots?(Lang.English ? $"Slot {i+1}" : $"Ranura {i+1}"):(Lang.English ? $"Slot {i+1} · locked" : $"Ranura {i+1} · cerrada"));
                boxes[i]=new ComboBox{ItemsSource=options,DisplayMemberPath="Label",SelectedValuePath="Serial",SelectedValue=assigned[i].Serial,IsEnabled=i<g.Slots,Padding=new Thickness(5)};
                pane.Children.Add(boxes[i]);
            }
            DialogFor(pane,()=>{
                if(type.SelectedValue==null||boxes.Any(b=>b.SelectedValue==null))throw new InvalidDataException((Lang.English ? "Check your selections." : "Comprueba las selecciones."));
                g.Apply((uint)type.SelectedValue,boxes.Select(x=>(uint)x.SelectedValue).ToArray());DrawGear();
            });
        });
    }
    private void SealClick(object sender,RoutedEventArgs e)
    {
        var pane=PanelFor((Lang.English ? "Change a free seal" : "Cambiar un sello libre"),(Lang.English ? "Remove an equipped seal before changing it. The seal ID stays the same." : "Para cambiar un sello equipado, retíralo primero del accesorio. El identificador del sello se mantiene."));
        var pool=Gear.Seals().Where(x=>x.Owner==0).ToArray();
        if(pool.Length==0){MessageBox.Show((Lang.English ? "No free seals." : "No hay sellos libres."));return;}
        Caption(pane,(Lang.English ? "Current seal" : "Sello actual"));
        var seal=new ComboBox{ItemsSource=pool,DisplayMemberPath="Label",SelectedIndex=0,Padding=new Thickness(6)};
        pane.Children.Add(seal);
        Caption(pane,(Lang.English ? "New bonus" : "Nueva bonificación"));
        var kind=new ComboBox{ItemsSource=Info.Instance().Item.Where(x=>Gear.IsSeal(x.Value)).ToArray(),DisplayMemberPath="Name",SelectedValuePath="Value",Padding=new Thickness(6)};
        pane.Children.Add(kind);
        DialogFor(pane,()=>{
            if(seal.SelectedItem is not Seal s || kind.SelectedValue is not uint id)throw new InvalidDataException((Lang.English ? "Choose a seal and its new bonus." : "Elige el sello y su nueva bonificación."));
            Gear.Transform(s,id);DrawGear();
        });
    }
}
