namespace StarryLoader;

/// <summary>A button with a few options, made with <see cref="StarryPage.AddChoice"/> or <see cref="StarryUI"/>.</summary>
public class StarryChoice
{
    private readonly string _title;
    private readonly string[] _options;
    private readonly Action<int> _onChange;
    private readonly Action<string> _show;
    private int _selected;

    internal StarryChoice(string title, IEnumerable<string> options, int selected, Action<int> onChange, Action<string> show)
    {
        _title = title;
        _options = options.ToArray();
        _onChange = onChange;
        _show = show;
        if (_options.Length == 0)
        {
            throw new ArgumentException($"{title} needs at least one option", nameof(options));
        }
        Selected = selected;
    }

    /// <summary>The number of the current option, from 0. Setting it changes the text, but doesn't report a change.</summary>
    public int Selected
    {
        get => _selected;
        set
        {
            if (value < 0 || value >= _options.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(value), $"{_title} has {_options.Length} options");
            }
            _selected = value;
            _show($"{_title}: {_options[value]}");
        }
    }

    public string SelectedText => _options[_selected];

    internal void Next()
    {
        Selected = (_selected + 1) % _options.Length;
        _onChange(_selected);
    }
}
