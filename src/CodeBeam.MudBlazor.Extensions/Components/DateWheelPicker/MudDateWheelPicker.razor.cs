using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using MudBlazor.Utilities;
using MudBlazor.Utilities.Exceptions;
using MudExtensions.Utilities;
using System.Globalization;

namespace MudExtensions
{
    /// <summary>
    /// 
    /// </summary>
    public partial class MudDateWheelPicker : MudBaseInput<DateTime?>
    {
        /// <summary>
        /// 
        /// </summary>
        public MudDateWheelPicker()
        {
            Converter = Conversions.From((DateTime? x) => x?.ToString(DateFormat), ParseText);
        }

        // Empty text clears the value; text that does not match DateFormat is a conversion error, not a silent null.
        private DateTime? ParseText(string? text)
        {
            if (string.IsNullOrEmpty(text))
                return null;

            return DateTime.TryParseExact(text, DateFormat, null, DateTimeStyles.None, out DateTime dt)
                ? dt
                : throw new ConversionException("Converter_InvalidDateTime", [], new FormatException(text));
        }

        // Since MudBlazor 9, MudInput.Text only holds the last parameter value; what the user types arrives through TextChanged.
        private string? _inputText;
        private bool _inputTextChanged;

        private void HandleInputTextChanged(string? text)
        {
            _inputText = text;
            _inputTextChanged = true;
        }

        /// <summary>
        /// 
        /// </summary>
        protected string? Classname =>
           new CssBuilder("mud-input-input-control")
           .AddClass(Class)
           .Build();
        DateTime dt;

        /// <summary>
        /// 
        /// </summary>
        public MudInput<string?> InputReference { get; private set; } = new();

        [CascadingParameter(Name = "Standalone")]
        internal bool StandaloneEx { get; set; } = true;

        /// <summary>
        /// CSS classes for popover content.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string? PopoverClass { get; set; }

        /// <summary>
        /// CSS styles for popover content.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string? PopoverStyle { get; set; }

        /// <summary>
        /// The date format that determines the text and wheel order. Default is Thread.CurrentThread.CurrentUICulture.DateTimeFormat.ShortDatePattern.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string DateFormat { get; set; } = Thread.CurrentThread.CurrentUICulture.DateTimeFormat.ShortDatePattern;

        /// <summary>
        /// If false, users have to click the "done" button to submit value before close popover. Default is true.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool SubmitOnClose { get; set; } = true;

        /// <summary>
        /// The minimum swipe delta to change wheel value on touch devices. Default is 30.
        /// </summary>
        [Parameter]
        public int Sensitivity { get; set; } = 30;

        /// <summary>
        /// The minimum selectable date.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public DateTime? MinDate { get; set; }

        /// <summary>
        /// The maximum selectable date.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public DateTime? MaxDate { get; set; }

        /// <summary>
        /// If true, the year wheel is disabled.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool FixYear { get; set; }

        /// <summary>
        /// If true, the month wheel is disabled.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool FixMonth { get; set; }

        /// <summary>
        /// If true, the hour wheel is disabled.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool FixHour { get; set; }

        /// <summary>
        /// If true, the minute wheel is disabled.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool FixMinute { get; set; }

        /// <summary>
        /// If true, the second wheel is disabled.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool FixSecond { get; set; }

        /// <summary>
        /// If true, the day wheel is disabled.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool FixDay { get; set; }

        /// <summary>
        /// If true, only adornment click opens popover and users can directly write to the input.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool Editable { get; set; }

        /// <summary>
        /// Determines the wheels are dense or not.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public bool Dense { get; set; }

        /// <summary>
        /// The color of various parts of the component.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Color Color { get; set; }

        /// <summary>
        /// The time wheels (hour, minute and second) color. If its inherit (by default) it takes the Color value.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Color ColorTime { get; set; } = Color.Inherit;

        /// <summary>
        /// Show wheel labels.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public bool ShowHeader { get; set; }

        /// <summary>
        /// Show toolbar that allows change between DateViews dynamically.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public bool ShowToolbar { get; set; }

        /// <summary>
        /// A class for provide all local strings at once.
        /// </summary>
        [Parameter]
        public DateWheelPickerLocalizedStrings LocalizedStrings { get; set; } = new();

        private string GetCounterText() => Counter == null ? string.Empty : (Counter == 0 ? (string.IsNullOrEmpty(ReadText) ? "0" : $"{ReadText.Length}") : ((string.IsNullOrEmpty(ReadText) ? "0" : $"{ReadText.Length}") + $" / {Counter}"));

        /// <summary>
        /// Show clear button.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool Clearable { get; set; } = false;

        /// <summary>
        /// Determines the view of wheels.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public DateView DateView { get; set; } = DateView.Date;

        int _day = 1;
        /// <summary>
        /// Displayed number range as days.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public List<int> Days { get; set; } = Enumerable.Range(1, 31).ToList();

        int _month = 1;
        /// <summary>
        /// Displayed number range as months.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public List<int> Months { get; set; } = Enumerable.Range(1, 12).ToList();

        int _year = DateTime.Today.Year;
        /// <summary>
        /// Displayed number range as years.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public List<int> Years { get; set; } = Enumerable.Range(1, 9999).ToList();

        int _hour = 0;
        /// <summary>
        /// Displayed number range as hours.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public List<int> Hours { get; set; } = Enumerable.Range(0, 24).ToList();

        int _minute = 0;
        /// <summary>
        /// Displayed number range as minutes.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public List<int> Minutes { get; set; } = Enumerable.Range(0, 60).ToList();

        int _second = 0;
        /// <summary>
        /// Displayed number range as seconds.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public List<int> Seconds { get; set; } = Enumerable.Range(0, 60).ToList();

        /// <summary>
        /// Max height of popover content. Default is 300.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public int MaxHeight { get; set; } = 300;

        internal bool _isOpen;

        /// <summary>
        /// The icon displayed as adornment in input.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public string? InputAdornmentIcon { get; set; } = Icons.Material.Filled.CalendarMonth;

        /// <summary>
        /// The adornment position in input.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Adornment InputAdornment { get; set; } = Adornment.End;

        /// <summary>
        /// Sets the anchor origin point for the popover.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Origin AnchorOrigin { get; set; } = Origin.TopCenter;

        /// <summary>
        /// Sets the transform origin point for the popover.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Origin TransformOrigin { get; set; } = Origin.TopCenter;

        /// <summary>
        /// If true, prevent scrolling while dropdown is open.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public bool LockScroll { get; set; } = false;

        /// <summary>
        /// Button click event for clear button. Called after text and value has been cleared.
        /// </summary>
        [Parameter] public EventCallback<MouseEventArgs> OnClearButtonClick { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="updateText"></param>
        /// <returns></returns>
        protected async Task UpdateValueAsync(bool updateText = true)
        {
            var _backUpValue = ReadValue;
            try
            {
                await SetValueAndUpdateTextAsync(new DateTime(_year, _month, _day, _hour, _minute, _second), updateText);
            }
            catch
            {
                await SetValueAndUpdateTextAsync(_backUpValue, updateText);
            }
        }

        /// <summary>
        /// Toggles the menu.
        /// </summary>
        /// <returns></returns>
        public async Task ToggleMenu()
        {
            if (Disabled || ReadOnly)
                return;
            if (_isOpen)
                await CloseMenu(SubmitOnClose);
            else
                await OpenMenu();
        }

        /// <summary>
        /// Opens the menu.
        /// </summary>
        /// <returns></returns>
        public async Task OpenMenu()
        {
            if (Disabled || ReadOnly)
                return;
            SetWheelValues();
            _isOpen = true;
            if (Editable)
            {
                await InputReference.FocusAsync();
            }

            StateHasChanged();
        }

        /// <summary>
        /// Closes the menu.
        /// </summary>
        /// <param name="submit"></param>
        /// <returns></returns>
        public async Task CloseMenu(bool submit)
        {
            _isOpen = false;
            if (SubmitOnClose || submit)
            {
                await UpdateValueAsync();
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        protected async Task HandleOnBlur()
        {
            if (!_inputTextChanged)
                return;

            _inputTextChanged = false;
            await SetTextAndUpdateValueAsync(_inputText, true);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        protected async Task HandleAdornmentClick()
        {
            await OpenMenu();
            await OnAdornmentClick.InvokeAsync();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dateView"></param>
        protected void ExpandDateView(DateView dateView = DateView.Date)
        {
            if (DateView == DateView.Both)
            {
                DateView = dateView;
            }
            else
            {
                DateView = DateView.Both;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        protected void ToggleDateView()
        {
            if (DateView == DateView.Date)
            {
                DateView = DateView.Time;
            }
            else
            {
                DateView = DateView.Date;
            }
        }

        private void RefreshDays()
        {
            var years = Enumerable.Range(1, 9999).ToList();

            if (MinDate.HasValue)
                years = years.Where(y => y >= MinDate.Value.Year).ToList();

            if (MaxDate.HasValue)
                years = years.Where(y => y <= MaxDate.Value.Year).ToList();

            Years = years;

            if (_year < Years.First())
                _year = Years.First();
            else if (_year > Years.Last())
                _year = Years.Last();

            var months = Enumerable.Range(1, 12).ToList();

            if (MinDate.HasValue && _year == MinDate.Value.Year)
                months = months.Where(m => m >= MinDate.Value.Month).ToList();

            if (MaxDate.HasValue && _year == MaxDate.Value.Year)
                months = months.Where(m => m <= MaxDate.Value.Month).ToList();

            Months = months;

            if (_month < Months.First())
                _month = Months.First();
            else if (_month > Months.Last())
                _month = Months.Last();

            int maxDay;
            try
            {
                var nextMonth = _month == 12 ? 1 : _month + 1;
                var nextYear = _month == 12 ? _year + 1 : _year;
                maxDay = new DateTime(nextYear, nextMonth, 1).AddDays(-1).Day;
            }
            catch
            {
                Days = new();
                return;
            }

            var days = Enumerable.Range(1, maxDay).ToList();

            if (MinDate.HasValue && _year == MinDate.Value.Year && _month == MinDate.Value.Month)
                days = days.Where(d => d >= MinDate.Value.Day).ToList();

            if (MaxDate.HasValue && _year == MaxDate.Value.Year && _month == MaxDate.Value.Month)
                days = days.Where(d => d <= MaxDate.Value.Day).ToList();

            Days = days;

            if (Days.Count == 0)
                _day = 1;
            else if (_day < Days.First())
                _day = Days.First();
            else if (_day > Days.Last())
                _day = Days.Last();
        }

        private void OnMonthChanged(int month)
        {
            _month = month;

            RefreshDays();
        }

        private void OnYearChanged(int year)
        {
            _year = year;
            RefreshDays();
        }

        /// <summary>
        /// 
        /// </summary>
        protected void SetWheelValues()
        {
            if (ReadValue == null)
            {
                return;
            }
            _day = ReadValue.Value.Day;
            _month = ReadValue.Value.Month;
            _year = ReadValue.Value.Year;
            _hour = ReadValue.Value.Hour;
            _minute = ReadValue.Value.Minute;
            _second = ReadValue.Value.Second;

            RefreshDays();
        }

        /// <summary>
        /// Focuses the component.
        /// </summary>
        /// <returns></returns>
        public override ValueTask FocusAsync()
        {
            return InputReference.FocusAsync();
        }

        /// <summary>
        /// Blur from the component.
        /// </summary>
        /// <returns></returns>
        public override ValueTask BlurAsync()
        {
            return InputReference.BlurAsync();
        }

        /// <summary>
        /// Focus and select all text.
        /// </summary>
        /// <returns></returns>
        public override ValueTask SelectAsync()
        {
            return InputReference.SelectAsync();
        }

        /// <summary>
        /// Focus and select partial text show with positions.
        /// </summary>
        /// <param name="pos1"></param>
        /// <param name="pos2"></param>
        /// <returns></returns>
        public override ValueTask SelectRangeAsync(int pos1, int pos2)
        {
            return InputReference.SelectRangeAsync(pos1, pos2);
        }

        /// <summary>
        /// 
        /// </summary>
        protected override async Task ResetValueAsync()
        {
            await InputReference.ResetAsync();
            await base.ResetValueAsync();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        protected bool HasSeconds()
        {
            if (DateFormat.Contains("s"))
            {
                return true;
            }
            return false;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="val"></param>
        /// <returns></returns>
        protected string NumberToString(int val)
        {
            return $"{val:00}";
        }

        /// <summary>
        /// Clear the text field, set Value to default(T) and Text to null
        /// </summary>
        /// <returns></returns>
        public async Task Clear()
        {
            await SetValueCoreAsync(null);
            await InputReference.SetText(null);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        protected async Task HandleClearButtonClick()
        {
            await Clear();
            await OnClearButtonClick.InvokeAsync();
        }

        /// <summary>
        /// Sets the input text from outside programmatically
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        public async Task SetText(string text)
        {
            if (InputReference != null)
                await InputReference.SetText(text);
        }

    }
}
