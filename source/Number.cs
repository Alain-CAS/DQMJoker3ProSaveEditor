using System.ComponentModel;

namespace DQMJoker3Pro
{
	internal class Number : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		private readonly uint mAddress;
		private readonly uint mSize;
		readonly int trait;
        public Number(uint address, uint size,int slot=-1)
		{
			trait=slot;
            mAddress = address;
			mSize = size;
		}

		public uint Value
		{
			get { return SaveData.Instance().ReadNumber(mAddress, mSize); }
			set
			{
				if(trait>=0 && !Monster.AllowedTrait(trait,value))return;
                SaveData.Instance().WriteNumber(mAddress, mSize, value);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
			}
		}
	}
}
