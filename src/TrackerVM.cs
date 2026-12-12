// Reinforcement Tracker - view model for the panel.
using TaleWorlds.Library;

namespace Bannerlord.ReinforcementTracker
{
    public class TrackerVM : ViewModel
    {
        private readonly MBBindingList<TrackerRowVM> _rows =
            new MBBindingList<TrackerRowVM>();
        private string _title = string.Empty;
        private string _footer = string.Empty;
        private string _footerLegend = string.Empty;
        private string _pageText = string.Empty;
        private bool _isVisible;
        private bool _isEmpty = true;
        private bool _showType = true;
        private bool _showMembers = true;
        private bool _showDistance = true;
        private bool _showShare = true;
        private bool _showClan = true;
        private bool _showVerdict = true;

        [DataSourceProperty]
        public MBBindingList<TrackerRowVM> Rows
        {
            get { return _rows; }
        }

        [DataSourceProperty]
        public string Title
        {
            get { return _title; }
            set
            {
                if (_title == value)
                {
                    return;
                }

                _title = value;
                OnPropertyChanged(nameof(Title));
            }
        }

        [DataSourceProperty]
        public string Footer
        {
            get { return _footer; }
            set
            {
                if (_footer == value)
                {
                    return;
                }

                _footer = value;
                OnPropertyChanged(nameof(Footer));
            }
        }

        [DataSourceProperty]
        public string FooterLegend
        {
            get { return _footerLegend; }
            set
            {
                if (_footerLegend == value)
                {
                    return;
                }

                _footerLegend = value;
                OnPropertyChanged(nameof(FooterLegend));
            }
        }

        [DataSourceProperty]
        public string PageText
        {
            get { return _pageText; }
            set
            {
                if (_pageText == value)
                {
                    return;
                }

                _pageText = value;
                OnPropertyChanged(nameof(PageText));
            }
        }

        [DataSourceProperty]
        public bool IsVisible
        {
            get { return _isVisible; }
            set
            {
                if (_isVisible == value)
                {
                    return;
                }

                _isVisible = value;
                OnPropertyChanged(nameof(IsVisible));
            }
        }

        [DataSourceProperty]
        public bool IsEmpty
        {
            get { return _isEmpty; }
            set
            {
                if (_isEmpty == value)
                {
                    return;
                }

                _isEmpty = value;
                OnPropertyChanged(nameof(IsEmpty));
            }
        }

        [DataSourceProperty]
        public string EmptyText
        {
            get { return Texts.NoCandidates; }
        }

        [DataSourceProperty]
        public string ColIndex
        {
            get { return Texts.ColIndex; }
        }

        [DataSourceProperty]
        public string ColSide
        {
            get { return Texts.ColSide; }
        }

        [DataSourceProperty]
        public string ColClan
        {
            get { return Texts.ColClan; }
        }

        [DataSourceProperty]
        public string ColName
        {
            get { return Texts.ColName; }
        }

        [DataSourceProperty]
        public string ColType
        {
            get { return Texts.ColType; }
        }

        [DataSourceProperty]
        public string ColMembers
        {
            get { return Texts.ColMembers; }
        }

        [DataSourceProperty]
        public string ColDistance
        {
            get { return Texts.ColDistance; }
        }

        [DataSourceProperty]
        public string ColTimer
        {
            get { return Texts.ColTimer; }
        }

        [DataSourceProperty]
        public string ColShare
        {
            get { return Texts.ColShare; }
        }

        [DataSourceProperty]
        public string ColVerdict
        {
            get { return Texts.ColVerdict; }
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
        public bool ShowShare
        {
            get { return _showShare; }
            set
            {
                if (_showShare == value)
                {
                    return;
                }

                _showShare = value;
                OnPropertyChanged(nameof(ShowShare));
            }
        }

        [DataSourceProperty]
        public bool ShowClan
        {
            get { return _showClan; }
            set
            {
                if (_showClan == value)
                {
                    return;
                }

                _showClan = value;
                OnPropertyChanged(nameof(ShowClan));
            }
        }

        [DataSourceProperty]
        public bool ShowVerdict
        {
            get { return _showVerdict; }
            set
            {
                if (_showVerdict == value)
                {
                    return;
                }

                _showVerdict = value;
                OnPropertyChanged(nameof(ShowVerdict));
            }
        }
    }
}
