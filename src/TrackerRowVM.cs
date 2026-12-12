// Reinforcement Tracker - one row of the candidate table.
using TaleWorlds.Library;

namespace Bannerlord.ReinforcementTracker
{
    public class TrackerRowVM : ViewModel
    {
        private string _index = string.Empty;
        private string _side = string.Empty;
        private string _sideColor = "#FFFFFFFF";
        private string _name = string.Empty;
        private string _type = string.Empty;
        private string _typeColor = "#FFFFFFCC";
        private string _members = string.Empty;
        private string _membersColor = "#FFFFFFFF";
        private string _distance = string.Empty;
        private string _distanceColor = "#9AA0A6FF";
        private string _timer = string.Empty;
        private string _timerColor = "#9AA0A6FF";
        private string _clan = string.Empty;
        private string _rate = string.Empty;
        private string _rateColor = "#9AA0A6FF";
        private bool _showMembers = true;
        private bool _showDistance = true;
        private bool _showTimer = true;
        private bool _showRate = true;

        [DataSourceProperty]
        public string Index
        {
            get { return _index; }
            set
            {
                if (_index == value)
                {
                    return;
                }

                _index = value;
                OnPropertyChanged(nameof(Index));
            }
        }

        [DataSourceProperty]
        public string Side
        {
            get { return _side; }
            set
            {
                if (_side == value)
                {
                    return;
                }

                _side = value;
                OnPropertyChanged(nameof(Side));
            }
        }

        [DataSourceProperty]
        public string SideColor
        {
            get { return _sideColor; }
            set
            {
                if (_sideColor == value)
                {
                    return;
                }

                _sideColor = value;
                OnPropertyChanged(nameof(SideColor));
            }
        }

        [DataSourceProperty]
        public string NameText
        {
            get { return _name; }
            set
            {
                if (_name == value)
                {
                    return;
                }

                _name = value;
                OnPropertyChanged(nameof(NameText));
            }
        }

        [DataSourceProperty]
        public string TypeText
        {
            get { return _type; }
            set
            {
                if (_type == value)
                {
                    return;
                }

                _type = value;
                OnPropertyChanged(nameof(TypeText));
            }
        }

        [DataSourceProperty]
        public string TypeColor
        {
            get { return _typeColor; }
            set
            {
                if (_typeColor == value)
                {
                    return;
                }

                _typeColor = value;
                OnPropertyChanged(nameof(TypeColor));
            }
        }

        [DataSourceProperty]
        public string MembersText
        {
            get { return _members; }
            set
            {
                if (_members == value)
                {
                    return;
                }

                _members = value;
                OnPropertyChanged(nameof(MembersText));
            }
        }

        [DataSourceProperty]
        public string MembersColor
        {
            get { return _membersColor; }
            set
            {
                if (_membersColor == value)
                {
                    return;
                }

                _membersColor = value;
                OnPropertyChanged(nameof(MembersColor));
            }
        }

        [DataSourceProperty]
        public string DistanceText
        {
            get { return _distance; }
            set
            {
                if (_distance == value)
                {
                    return;
                }

                _distance = value;
                OnPropertyChanged(nameof(DistanceText));
            }
        }

        [DataSourceProperty]
        public string DistanceColor
        {
            get { return _distanceColor; }
            set
            {
                if (_distanceColor == value)
                {
                    return;
                }

                _distanceColor = value;
                OnPropertyChanged(nameof(DistanceColor));
            }
        }

        [DataSourceProperty]
        public string TimerText
        {
            get { return _timer; }
            set
            {
                if (_timer == value)
                {
                    return;
                }

                _timer = value;
                OnPropertyChanged(nameof(TimerText));
            }
        }

        [DataSourceProperty]
        public string TimerColor
        {
            get { return _timerColor; }
            set
            {
                if (_timerColor == value)
                {
                    return;
                }

                _timerColor = value;
                OnPropertyChanged(nameof(TimerColor));
            }
        }

        [DataSourceProperty]
        public string RateText
        {
            get { return _rate; }
            set
            {
                if (_rate == value)
                {
                    return;
                }

                _rate = value;
                OnPropertyChanged(nameof(RateText));
            }
        }

        [DataSourceProperty]
        public string RateColor
        {
            get { return _rateColor; }
            set
            {
                if (_rateColor == value)
                {
                    return;
                }

                _rateColor = value;
                OnPropertyChanged(nameof(RateColor));
            }
        }

        [DataSourceProperty]
        public string ClanText
        {
            get { return _clan; }
            set
            {
                if (_clan == value)
                {
                    return;
                }

                _clan = value;
                OnPropertyChanged(nameof(ClanText));
            }
        }

        [DataSourceProperty]
        public bool ShowMembers
        {
            get { return _showMembers; }
            set
            {
                if (_showMembers == value)
                {
                    return;
                }

                _showMembers = value;
                OnPropertyChanged(nameof(ShowMembers));
            }
        }

        [DataSourceProperty]
        public bool ShowDistance
        {
            get { return _showDistance; }
            set
            {
                if (_showDistance == value)
                {
                    return;
                }

                _showDistance = value;
                OnPropertyChanged(nameof(ShowDistance));
            }
        }

        [DataSourceProperty]
        public bool ShowTimer
        {
            get { return _showTimer; }
            set
            {
                if (_showTimer == value)
                {
                    return;
                }

                _showTimer = value;
                OnPropertyChanged(nameof(ShowTimer));
            }
        }

        [DataSourceProperty]
        public bool ShowRate
        {
            get { return _showRate; }
            set
            {
                if (_showRate == value)
                {
                    return;
                }

                _showRate = value;
                OnPropertyChanged(nameof(ShowRate));
            }
        }
    }
}
