using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DQMJoker3Pro
{
	/// <summary>
	/// ChoiceWindow.xaml — selección de entradas
	/// </summary>
	public partial class ChoiceWindow : Window
	{
		public enum eType
		{
			eType,
			eProperty,
			eSkill, eItem,
		}
		internal Monster? Subject {get;set;}
        internal int Slot {get;set;}
        public uint ID { get; set; }
		public eType Type { get; set; }

		public ChoiceWindow()
		{
			InitializeComponent(); Lang.Labels(this)();
		}

		private void Window_Loaded(object sender, RoutedEventArgs e)
		{
			if(Type==eType.eType) Tag="Species";
            Title = Type switch { eType.eSkill => (Lang.English ? "Select skill" : "Seleccionar habilidad"), eType.eProperty => (Lang.English ? "Select trait" : "Seleccionar rasgo"), eType.eItem => (Lang.English ? "Items · Read only" : "Objetos · Solo consulta"), _ => (Lang.English ? "Select species" : "Seleccionar especie") };
            if (Type == eType.eItem) ButtonDecision.Visibility = Visibility.Collapsed;
            CreateItemList("");
			TextBoxFilter.Focus();
		}

		private void TextBoxFilter_TextChanged(object sender, TextChangedEventArgs e)
		{
			CreateItemList(TextBoxFilter.Text);
		}

		private void ListBoxItem_SelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			ButtonDecision.IsEnabled = ListBoxItem.SelectedIndex >= 0;
            if(Type==eType.eProperty)
            {
                TraitHint.Visibility=Visibility.Visible;
                TraitHint.Text="";
                if(ListBoxItem.SelectedItem is NameValueInfo item && Subject!=null && Slot>=0)
                {
                    var ids=Subject.TraitIds;
                    ids[Slot]=item.Value;
                    var estimate=Budget.For(ids,Subject.Plus);
                    TraitHint.Text=$"{Profile.Price(item.Value)}   {GameTables.TraitText(item.Value)}\n{estimate.Summary}\n{estimate.Advice}";
                    if(item.Value!=0 && ids.Count(v=>v==item.Value)>1)TraitHint.Text+=(Lang.English ? "\nTrait already assigned." : "\nEste rasgo ya está asignado.");
                    if(Subject.IssuesFor(ids) is {Length:>0} issues)TraitHint.Text+="\n⚠ "+issues;
                    if(Slot>0 && item.Value is >=70 and <=74)TraitHint.Text+=(Lang.English ? "\nSize belongs in the first slot." : "\nEl tamaño corresponde a la primera posición.");
                }
            }
		}

		private void ListBoxItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
		{
			ButtonDecision_Click(sender, e);
		}

		private void ButtonDecision_Click(object sender, RoutedEventArgs e)
		{
			if (Type == eType.eItem || ListBoxItem.SelectedItem is not NameValueInfo item) return;
			ID = item.Value;
			Close();
		}

		private void CreateItemList(String filter)
		{
			ListBoxItem.Items.Clear();
			var items = Info.Instance().Type;
            if (Type == eType.eItem) items = Info.Instance().Item;
			if (Type == eType.eSkill) items = Info.Instance().Skill;
			else if(Type == eType.eProperty) items = Info.Instance().Property;

			foreach (var item in items)
			{
				if(Type==eType.eProperty && Subject!=null && !Monster.AllowedTrait(Slot,item.Value))continue;
                if (String.IsNullOrEmpty(filter) || item.Value.ToString() == filter || item.Spanish.Contains(filter,StringComparison.OrdinalIgnoreCase) || (Type==eType.eProperty && Profile.Glossary.GetValueOrDefault(item.Value)?.Alias.Contains(filter,StringComparison.OrdinalIgnoreCase)==true) || (Type==eType.eType && Species.Resolve(item.Value)?.English.Contains(filter,StringComparison.OrdinalIgnoreCase)==true) || System.Globalization.CultureInfo.GetCultureInfo("es-ES").CompareInfo.IndexOf(item.Name, filter, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0)
				{
					ListBoxItem.Items.Add(item);
				}
			}
		}
	}
}
