using System.Collections.ObjectModel;
using System.ComponentModel;

namespace DQMJoker3Pro
{
	internal partial class Monster : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public Number Type { get; private set; }
		public ObservableCollection<Number> Propertys { get; private set; } = new ObservableCollection<Number>();
		public ObservableCollection<Skill> Skills { get; private set; } = new ObservableCollection<Skill>();

		public Monster(uint address)
		{
			mAddress = address;

			Type = new Number(address + 24, 2);
            Type.PropertyChanged+=(_,_)=>RefreshCosts();
			for (uint i = 0; i < 9; i++)
			{
				Propertys.Add(new Number(address + 64 + i * 2, 2,(int)i));
                Propertys.Last().PropertyChanged+=(_,_)=>RefreshCosts();
			}
			for (uint i = 0; i < 7; i++)
			{
				Skills.Add(new Skill(address + 82 + i * 4));
                Skills.Last().PropertyChanged+=(_,_)=>PropertyChanged?.Invoke(this,new(nameof(SizeWarning)));
			}
		}

		public String Name
		{
			get { return SaveData.Instance().ReadText(mAddress, 22); }
			set
			{
				SaveData.Instance().WriteText(mAddress, 22, value);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
			}
		}

		public uint Lv
		{
			get { return SaveData.Instance().ReadNumber(mAddress + 42, 1); }
			set
			{
				Util.WriteNumber(mAddress + 42, 1, value, 1, 120);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Lv)));
			}
		}

		public uint MaxHP
		{
			get { return SaveData.Instance().ReadNumber(mAddress + 26, 2); }
			set
			{
				SetBase(26,value,1);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MaxHP)));
			}
		}

		public uint MaxMP
		{
			get { return SaveData.Instance().ReadNumber(mAddress + 28, 2); }
			set
			{
				SetBase(28,value,0);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MaxMP)));
			}
		}

		public uint HP
		{
			get { return SaveData.Instance().ReadNumber(mAddress + 30, 2); }
			set
			{
				Util.WriteNumber(mAddress + 30, 2, value, 0, 9999);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HP)));
			}
		}

		public uint MP
		{
			get { return SaveData.Instance().ReadNumber(mAddress + 32, 2); }
			set
			{
				Util.WriteNumber(mAddress + 32, 2, value, 0, 9999);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MP)));
			}
		}

		public uint Offense
		{
			get { return SaveData.Instance().ReadNumber(mAddress + 34, 2); }
			set
			{
				SetBase(34,value,0);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Offense)));
			}
		}

		public uint Defense
		{
			get { return SaveData.Instance().ReadNumber(mAddress + 36, 2); }
			set
			{
				SetBase(36,value,0);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Defense)));
			}
		}

		public uint Speed
		{
			get { return SaveData.Instance().ReadNumber(mAddress + 38, 2); }
			set
			{
				SetBase(38,value,0);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Speed)));
			}
		}

		public uint Wise
		{
			get { return SaveData.Instance().ReadNumber(mAddress + 40, 2); }
			set
			{
				SetBase(40,value,0);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Wise)));
			}
		}

		public uint Exp
		{
			get { return SaveData.Instance().ReadNumber(mAddress + 44, 4); }
			set
			{
				Util.WriteNumber(mAddress + 44, 4, value, 0, DoubleStar?99999999u:9999999u);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Exp)));
			}
		}

		public uint NextExp => SaveData.Instance().ReadNumber(mAddress + 48, 4);
        public string PlusLabel => DoubleStar ? "★★" : Plus == 100 ? "+100 (X)" : $"+{Plus}";
        public uint Plus
        {
            get => SaveData.Instance().ReadNumber(mAddress + 56, 1);
            set
            {
                if (value > 100 || Plus == value || DoubleStar) return;
                SaveData.Instance().WriteNumber(mAddress + 56, 1, value);
                PropertyChanged?.Invoke(this, new(nameof(Plus)));
                StageChanged();
            }
        }

        public uint SkillPoint
		{
			get { return SaveData.Instance().ReadNumber(mAddress + 54, 2); }
			set
			{
				Util.WriteNumber(mAddress + 54, 2, value, 0, 999);
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SkillPoint)));
			}
		}

		private readonly uint mAddress;
	}
}
