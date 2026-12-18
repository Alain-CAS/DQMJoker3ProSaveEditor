using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace DQMJoker3Pro
{
	/// <summary>
	/// Interaction logic for MainWindow.xaml
	/// </summary>
	public partial class MainWindow : Window
	{
		public MainWindow()
		{
			InitializeComponent();
            InstallStatMeters();
            Title = (Lang.English ? "DQM Joker 3 Professional (3DS) — Save Editor 7.5.2" : "DQM Joker 3 Professional (3DS) — Editor de partidas 7.5.2");
            InstallLanguage();
            PlusBox.ItemsSource = Enumerable.Range(0,101).Select(n=>new {Value=(uint)n, Text=n==100 ? "+100 (X)" : "+"+n}).ToArray();
		}

		private void Window_PreviewDragOver(object sender, DragEventArgs e)
		{
			e.Handled = e.Data.GetDataPresent(DataFormats.FileDrop);
		}

		private void Window_Drop(object sender, DragEventArgs e)
		{
			String[]? files = e.Data.GetData(DataFormats.FileDrop) as String[];
			if (files == null || files.Length==0) return;

			FileOpen(files[0], false);
		}

		private void MenuItemFileOpen_Click(object sender, RoutedEventArgs e)
		{
			FileOpen(false);
		}

		private void MenuItemFileForceOpen_Click(object sender, RoutedEventArgs e)
		{
			FileOpen(true);
		}

		private void MenuItemFileSave_Click(object sender, RoutedEventArgs e)
		{
			if (MessageBox.Show(PendingSizes()+RiskText()+(Lang.English ? "Overwrite the open save? A copy will be kept in the backup folder.\n" : "¿Sobrescribir la partida abierta? Se conservará una copia en backup.\n") + SaveData.Instance().CurrentPath, (Lang.English ? "Confirm save" : "Confirmar guardado"), MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)!=MessageBoxResult.Yes) return;
            try { if (SaveData.Instance().Save()) MessageBox.Show((Lang.English ? "Game saved." : "Partida guardada."), (Lang.English ? "Save" : "Guardar")); }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
            { MessageBox.Show((Lang.English ? "Unable to save." : "No se pudo guardar la partida."), (Lang.English ? "Save" : "Guardar")); }
		}

		private void MenuItemFileImport_Click(object sender, RoutedEventArgs e)
		{
			var dlg = new OpenFileDialog();
			if (dlg.ShowDialog() == false) return;

			if (!SaveData.Instance().Import(dlg.FileName)) { MessageBox.Show((Lang.English ? "Data size differs from the open save." : "El tamaño de los datos no coincide con la partida abierta."), (Lang.English ? "Import" : "Importar")); return; }
			LoadedSave();
		}

		private void MenuItemFileExport_Click(object sender, RoutedEventArgs e)
		{
			var dlg = new SaveFileDialog();
			if (dlg.ShowDialog() == false) return;

			SaveData.Instance().Export(dlg.FileName);
		}

		private void MenuItemFileExit_Click(object sender, RoutedEventArgs e)
		{
			Close();
		}

		private void ButtonChoiceMonsterType_Click(object sender, RoutedEventArgs e)
		{
			var number = (sender as Button)?.DataContext as Number;
			if (number == null) return;

			number.Value = Choice(ChoiceWindow.eType.eType, number.Value);
		}

		private void ButtonChoiceMonsterProperty_Click(object sender, RoutedEventArgs e)
		{
			var number = (sender as Button)?.DataContext as Number;
			if (number == null) return;

			if(ListBoxMonster.SelectedItem is not Monster monster)return;
            if(monster.Propertys.IndexOf(number)==0){SizeClick(sender,e);return;}
            var dlg=new ChoiceWindow{Owner=this,ID=number.Value,Type=ChoiceWindow.eType.eProperty,Subject=monster,Slot=monster.Propertys.IndexOf(number)};
            dlg.ShowDialog();
            if(dlg.ID!=number.Value)number.Value=dlg.ID;
		}

		private void ButtonChoiceMonsterSkill_Click(object sender, RoutedEventArgs e)
		{
			var skill = (sender as Button)?.DataContext as Skill;
			if (skill == null) return;

			skill.ID = Choice(ChoiceWindow.eType.eSkill, skill.ID);
		}

		private void FileOpen(bool force)
		{
			var dlg = new OpenFileDialog();
			if (dlg.ShowDialog() == false) return;
			FileOpen(dlg.FileName, force);
		}

		private void FileOpen(String filename, bool force)
		{
			try
            {
                if (!SaveData.Instance().Open(filename, force)) throw new System.IO.InvalidDataException();
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or System.IO.InvalidDataException)
			{
				MessageBox.Show((Lang.English ? "Could not open or back up this save. Check the file and permissions." : "No se pudo abrir la partida o crear su copia de seguridad. Comprueba el archivo y los permisos."), (Lang.English ? "Open save" : "Abrir partida"), MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}
			LoadedSave();
		}

		private void ShowItems(object sender, RoutedEventArgs e)
        {
            Choice(ChoiceWindow.eType.eItem, 0);
        }

        private uint Choice(ChoiceWindow.eType type, uint id)
		{
			var dlg = new ChoiceWindow { Owner = this };
			dlg.ID = id;
			dlg.Type = type;
			dlg.ShowDialog();
			return dlg.ID;
		}
	}
}