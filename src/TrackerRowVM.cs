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
        private string _members = string.Empty;
        private string _distance = string.Empty;
        private string _timer = string.Empty;
        private string _state = string.Empty;
        private string _stateColor = "#FFFFFFFF";
        private bool _showType = true;
        private bool _showMembers = true;
        private bool _showDistance = true;
        private bool _showState = true;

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
        public string StateText
        {
            get { return _state; }
            set
            {
                if (_state == value)
                {
                    return;
                }

                _state = value;
                OnPropertyChanged(nameof(StateText));
            }
        }

        [DataSourceProperty]
        public string StateColor
        {
            get { return _stateColor; }
            set
            {
                if (_stateColor == value)
                {
                    return;
                }

                _stateColor = value;
                OnPropertyChanged(nameof(StateColor));
            }
        }

        [DataSourceProperty]
        public bool ShowType
        {
            get { return _showType; }
            set
            {
                if (_showType == value)
                {
                    return;
                }

                _showType = value;
                OnPropertyChanged(nameof(ShowType));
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
        public bool ShowState
        {
            get { return _showState; }
            set
            {
                if (_showState == value)
                {
                    return;
                }

                _showState = value;
                OnPropertyChanged(nameof(ShowState));
            }
        }
    }
}
