// Reinforcement Tracker - view model for the panel.
using TaleWorlds.Library;

namespace Bannerlord.ReinforcementTracker
{
    public class TrackerVM : ViewModel
    {
        private string _text = string.Empty;
        private bool _isVisible;

        [DataSourceProperty]
        public string Text
        {
            get
            {
                return _text;
            }
            set
            {
                if (_text == value)
                {
                    return;
                }

                _text = value;
                OnPropertyChanged("Text");
            }
        }

        [DataSourceProperty]
        public bool IsVisible
        {
            get
            {
                return _isVisible;
            }
            set
            {
                if (_isVisible == value)
                {
                    return;
                }

                _isVisible = value;
                OnPropertyChanged("IsVisible");
            }
        }

    }
}
