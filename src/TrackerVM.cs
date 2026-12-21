// Reinforcement Tracker - view model for the panel.
using System;
using MCM.Common;
using TaleWorlds.Library;

namespace Bannerlord.ReinforcementTracker
{
    public class TrackerVM : ViewModel
    {
        private readonly MBBindingList<TrackerRowVM> _rows =
            new MBBindingList<TrackerRowVM>();
        private string _title = string.Empty;
        private string _titlePrefix = string.Empty;
        private string _titleSeparator = string.Empty;
        private string _titleSuffix = string.Empty;
        private string _friendlyCount = string.Empty;
        private string _enemyCount = string.Empty;
        private string _footer = string.Empty;
        private string _footerLegend = string.Empty;
        private string _pageText = string.Empty;
        private bool _isVisible;
        private bool _isEmpty = true;
        private bool _showMembers = true;
        private bool _showDistance = true;
        private bool _showTimer = true;
        private bool _showRate = true;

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
        public string TitlePrefix
        {
            get { return _titlePrefix; }
            set
            {
                if (_titlePrefix == value)
                {
                    return;
                }

                _titlePrefix = value;
                OnPropertyChanged(nameof(TitlePrefix));
            }
        }

        [DataSourceProperty]
        public string TitleSeparator
        {
            get { return _titleSeparator; }
            set
            {
                if (_titleSeparator == value)
                {
                    return;
                }

                _titleSeparator = value;
                OnPropertyChanged(nameof(TitleSeparator));
            }
        }

        [DataSourceProperty]
        public string TitleSuffix
        {
            get { return _titleSuffix; }
            set
            {
                if (_titleSuffix == value)
                {
                    return;
                }

                _titleSuffix = value;
                OnPropertyChanged(nameof(TitleSuffix));
            }
        }

        [DataSourceProperty]
        public string FriendlyCount
        {
            get { return _friendlyCount; }
            set
            {
                if (_friendlyCount == value)
                {
                    return;
                }

                _friendlyCount = value;
                OnPropertyChanged(nameof(FriendlyCount));
            }
        }

        [DataSourceProperty]
        public string EnemyCount
        {
            get { return _enemyCount; }
            set
            {
                if (_enemyCount == value)
                {
                    return;
                }

                _enemyCount = value;
                OnPropertyChanged(nameof(EnemyCount));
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

        private bool _degraded;

        [DataSourceProperty]
        public bool Degraded
        {
            get { return _degraded; }
            set
            {
                if (_degraded == value)
                {
                    return;
                }

                _degraded = value;
                OnPropertyChanged(nameof(Degraded));
                OnPropertyChanged(nameof(ColRate));
            }
        }

        [DataSourceProperty]
        public string ColRate
        {
            get { return Texts.ColRate + (_degraded ? "*" : ""); }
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
