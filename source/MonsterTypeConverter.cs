using System.Globalization;
using System.Windows.Data;

namespace DQMJoker3Pro
{
	internal class MonsterTypeConverter : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			if (value is not uint id) return "";
			var info = Info.Instance().Search(Info.Instance().Type, id);
			return info == null ? $"ID {id}" : info.Name;
		}

		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}
}
