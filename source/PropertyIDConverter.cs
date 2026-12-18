using System.Globalization;
using System.Windows.Data;

namespace DQMJoker3Pro
{
	internal class PropertyIDConverter : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			if (value is not uint id) return "";
			if(parameter as string=="Price")return Profile.Price(id);
            if(parameter as string=="Help")return GameTables.TraitText(id);
            var info = Info.Instance().Search(Info.Instance().Property, id);
			return info == null ? $"ID {id}" : info.Name;
		}

		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}
}
