using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace DQMJoker3Pro;

internal partial class Monster
{
    static bool Empty(byte[] row)=>Specimen.Blank(row);
    public bool EmptyPattern=>Empty(Data.ReadValue(mAddress,64));
    // Se exige una coincidencia completa fuera del bloque de progreso.
    public byte[] Prior(string path)
    {
        var copy=SaveData.ReadCopy(path);
        var matches=Enumerable.Range(0,500).Select(i=>0x3ecu+240u*(uint)i)
            .Where(a=>copy.ReadNumber(a-4,4)==Serial && copy.ReadNumber(a+24,2)!=0).ToArray();
        if(Serial==0 || matches.Length!=1)throw new InvalidDataException((Lang.English ? "No unique monster with this serial. Try another backup of the same save." : "La copia no contiene un ejemplar único con esta serie. Prueba otra copia de la misma partida."));
        var row=copy.ReadValue(matches[0],236);
        ValidatePrior(row);
        return row;
    }
    void ValidatePrior(byte[] row)
    {
        var now=Data.ReadValue(mAddress,236);
        if(row.Length!=236 || !row.AsSpan(0,26).SequenceEqual(now.AsSpan(0,26)) ||
            !row.AsSpan(64).SequenceEqual(now.AsSpan(64)) || row[57]!=now[57])
            throw new InvalidDataException((Lang.English ? "Species, nickname, traits, skills, pedigree or other data differ. Records cannot be merged." : "La especie, el apodo, los rasgos, las habilidades, el linaje u otros datos no coinciden. No se mezclarán registros."));
        if(Empty(row))throw new InvalidDataException((Lang.English ? "Data already missing in this copy. Try an earlier backup." : "El ejemplar ya presenta el patrón de campos vacíos en esa copia. Busca una anterior a la modificación."));
        if(row.SequenceEqual(now))throw new InvalidDataException((Lang.English ? "Monster already matches backup." : "El ejemplar ya coincide con la copia."));
    }
    public void Rollback(byte[] row)
    {
        ValidatePrior(row);
        Data.WriteValue(mAddress+26,row[26..64]);
        PropertyChanged?.Invoke(this,new System.ComponentModel.PropertyChangedEventArgs(string.Empty));
        RefreshCosts();
    }
    public string PreviewPrior(byte[] row)
    {
        ValidatePrior(row);
        var now=Data.ReadValue(mAddress,236);
        var names=new[]{(Lang.English ? "Base HP" : "PV base"),(Lang.English ? "Base MP" : "PM base"),(Lang.English ? "HP" : "PV"),(Lang.English ? "MP" : "PM"),(Lang.English ? "Attack" : "Ataque"),(Lang.English ? "Defence" : "Defensa"),(Lang.English ? "Agility" : "Agilidad"),(Lang.English ? "Wisdom" : "Sabiduría"),(Lang.English ? "Level" : "Nivel"),(Lang.English ? "EXP" : "EXP"),(Lang.English ? "Next EXP" : "EXP siguiente"),(Lang.English ? "Free points" : "Puntos libres"),(Lang.English ? "Synthesis" : "Síntesis")};
        int[] offsets=[26,28,30,32,34,36,38,40,42,44,48,54,56];
        uint Read(byte[] a,int i)=>i switch{44 or 48=>BitConverter.ToUInt32(a,i),42 or 56=>a[i],_=>BitConverter.ToUInt16(a,i)};
        var changes=offsets.Select((i,k)=>(names[k],a:Read(now,i),b:Read(row,i))).Where(x=>x.a!=x.b)
            .Select(x=>$"{x.Item1}   {x.a} → {x.b}");
        return (((now[61]^row[61])&4)!=0?(Lang.English ? "★★ mode will also change.\n" : "También cambiará la modalidad ★★.\n"):"")+string.Join("\n",changes)+(Lang.English ? "\nInternal data will be restored too. Later progress will be lost. In-game eligibility is not guaranteed." : "\nSe restaurará también el estado interno de ese ejemplar. Se perderá su progreso posterior a la copia. La validez en el juego no está garantizada.");
    }
}

public partial class MainWindow
{
    Dictionary<uint,byte[]> openedStats=new();
    void RememberStats()=>openedStats=Model.Monsters.ToDictionary(m=>m.Slot,m=>SaveData.Instance().ReadValue(0x3ec+240*m.Slot+26,38));
    string RiskText()
    {
        int count=Model.Monsters.Count(m=>!openedStats.TryGetValue(m.Slot,out var old) ||
            !old.SequenceEqual(SaveData.Instance().ReadValue(0x3ec+240*m.Slot+26,38)));
        return count==0?"":(Lang.English ? $"{count} new monsters or monsters with changed stats or progress. The game may flag them and their offspring as invalid. Keep a backup.\n\n" : $"Hay {count} ejemplares nuevos o con cambios en estadísticas o progreso. El juego podría marcar al ejemplar y su descendencia como inválidos. Conserva una copia anterior a los cambios.\n\n");
    }
    void RecoverClick(object sender,RoutedEventArgs e)
    {
        if(ReviewGrid.SelectedItem is not Finding f){MessageBox.Show((Lang.English ? "Select a monster from the list." : "Selecciona un monstruo de la lista."));return;}
        var m=f.Target;
        var folder=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(SaveData.Instance().CurrentPath))!,"backup");
        var dlg=new OpenFileDialog{Title=(Lang.English ? "Backup from before editing · " : "Copia de la misma partida anterior a la edición · ")+m.Name,Filter=(Lang.English ? "Saves and backups\u007c*.*" : "Partidas y copias|*.*")};
        if(Directory.Exists(folder))dlg.InitialDirectory=folder;
        if(dlg.ShowDialog(this)!=true)return;
        Attempt(()=>{
            var row=m.Prior(dlg.FileName);
            var p=PanelFor((Lang.English ? "Restore · " : "Recuperar · ")+m.Name+" · N.º "+m.Serial,Path.GetFileName(dlg.FileName)+"\n\n"+m.PreviewPrior(row));
            DialogFor(p,()=>{
                m.Rollback(row);
                RefreshTab();
                ReviewGrid.SelectedItem=ReviewGrid.Items.Cast<Finding>().FirstOrDefault(x=>x.Target==m);
                if(ReviewGrid.SelectedItem!=null)ReviewGrid.ScrollIntoView(ReviewGrid.SelectedItem);
            });
        });
    }
}
