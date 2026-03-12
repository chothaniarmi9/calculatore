using System;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;

using CalculatorApp.Helpers;
using CalculatorApp.Models;

namespace CalculatorApp.ViewModels;

/// <summary>
/// View model for the calculator, handling user interaction and UI state.
/// </summary>
public sealed class CalculatorViewModel : INotifyPropertyChanged
{
    private string _currentInput = "0";
    private string _expression = string.Empty;
    private double? _accumulator;
    private char? _pendingOperator;
    private bool _resetInputOnNextDigit;
    private bool _isError;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets the main display text.
    /// </summary>
    public string Display
    {
        get => _currentInput;
        private set => SetField(ref _currentInput, value);
    }

    /// <summary>
    /// Gets the expression shown above the main display.
    /// </summary>
    public string Expression
    {
        get => _expression;
        private set => SetField(ref _expression, value);
    }

    /// <summary>
    /// Command used to input a digit.
    /// </summary>
    public ICommand DigitCommand { get; }

    /// <summary>
    /// Command used to input the decimal separator.
    /// </summary>
    public ICommand DecimalCommand { get; }

    /// <summary>
    /// Command used to choose an operator.
    /// </summary>
    public ICommand OperatorCommand { get; }

    /// <summary>
    /// Command used to evaluate the current expression.
    /// </summary>
    public ICommand EqualsCommand { get; }

    /// <summary>
    /// Command used to clear all state.
    /// </summary>
    public ICommand ClearCommand { get; }

    /// <summary>
    /// Command used to clear only the current entry.
    /// </summary>
    public ICommand ClearEntryCommand { get; }

    /// <summary>
    /// Command used to toggle the sign of the current value.
    /// </summary>
    public ICommand ToggleSignCommand { get; }

    /// <summary>
    /// Command used to apply a percentage operation.
    /// </summary>
    public ICommand PercentCommand { get; }

    /// <summary>
    /// Command used to delete the last character.
    /// </summary>
    public ICommand BackspaceCommand { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="CalculatorViewModel"/> class.
    /// </summary>
    public CalculatorViewModel()
    {
        DigitCommand = new RelayCommand(p => InputDigit(p?.ToString() ?? string.Empty));
        DecimalCommand = new RelayCommand(_ => InputDecimal());
        OperatorCommand = new RelayCommand(p => SetOperator(ParseOperator(p?.ToString())));
        EqualsCommand = new RelayCommand(_ => Evaluate());
        ClearCommand = new RelayCommand(_ => ClearAll());
        ClearEntryCommand = new RelayCommand(_ => ClearEntry());
        ToggleSignCommand = new RelayCommand(_ => ToggleSign());
        PercentCommand = new RelayCommand(_ => ApplyPercent());
        BackspaceCommand = new RelayCommand(_ => Backspace());
    }

    /// <summary>
    /// Handles a keyboard key press from the view.
    /// </summary>
    /// <param name="e">The key event arguments.</param>
    public void HandleKey(System.Windows.Input.KeyEventArgs e)
    {
        if (e == null) return;

        var key = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key;

        switch (key)
        {
            case >= System.Windows.Input.Key.D0 and <= System.Windows.Input.Key.D9:
                InputDigit(((int)key - (int)System.Windows.Input.Key.D0).ToString(CultureInfo.InvariantCulture));
                e.Handled = true;
                break;
            case >= System.Windows.Input.Key.NumPad0 and <= System.Windows.Input.Key.NumPad9:
                InputDigit(((int)key - (int)System.Windows.Input.Key.NumPad0).ToString(CultureInfo.InvariantCulture));
                e.Handled = true;
                break;
            case System.Windows.Input.Key.Add:
            case System.Windows.Input.Key.OemPlus when (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift:
                SetOperator('+');
                e.Handled = true;
                break;
            case System.Windows.Input.Key.Subtract:
            case System.Windows.Input.Key.OemMinus:
                SetOperator('−');
                e.Handled = true;
                break;
            case System.Windows.Input.Key.Multiply:
                SetOperator('×');
                e.Handled = true;
                break;
            case System.Windows.Input.Key.Divide:
            case System.Windows.Input.Key.Oem2:
                SetOperator('÷');
                e.Handled = true;
                break;
            case System.Windows.Input.Key.Decimal:
            case System.Windows.Input.Key.OemComma:
            case System.Windows.Input.Key.OemPeriod:
                InputDecimal();
                e.Handled = true;
                break;
            case System.Windows.Input.Key.Enter:
                Evaluate();
                e.Handled = true;
                break;
            case System.Windows.Input.Key.Back:
                Backspace();
                e.Handled = true;
                break;
            case System.Windows.Input.Key.Escape:
                ClearAll();
                e.Handled = true;
                break;
        }
    }

    private static char ParseOperator(string? symbol) =>
        symbol is { Length: > 0 } s ? s[0] : '+';

    private void InputDigit(string digit)
    {
        if (_isError)
        {
            ClearAll();
        }

        if (_resetInputOnNextDigit)
        {
            Display = "0";
            _resetInputOnNextDigit = false;
        }

        if (digit.Length != 1 || !char.IsDigit(digit[0]))
        {
            return;
        }

        Display = Display == "0" ? digit : Display + digit;
    }

    private void InputDecimal()
    {
        if (_isError)
        {
            ClearAll();
        }

        if (_resetInputOnNextDigit)
        {
            Display = "0";
            _resetInputOnNextDigit = false;
        }

        var separator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
        if (!Display.Contains(separator, StringComparison.Ordinal))
        {
            Display += separator;
        }
    }

    private void SetOperator(char op)
    {
        if (_isError)
        {
            ClearAll();
        }

        if (!double.TryParse(Display, out var value))
        {
            return;
        }

        if (_accumulator is null)
        {
            _accumulator = value;
        }
        else if (_pendingOperator is { } pending)
        {
            var (result, isError) = CalculatorEngine.TryCalculate(_accumulator.Value, value, pending);
            _isError = isError || result.Equals("Error", StringComparison.OrdinalIgnoreCase);
            Display = result;
            _accumulator = _isError || !double.TryParse(result, out var parsed) ? null : parsed;
        }

        _pendingOperator = op;
        Expression = $"{_accumulator} {op}";
        _resetInputOnNextDigit = true;
    }

    private void Evaluate()
    {
        if (_isError)
        {
            ClearAll();
            return;
        }

        if (_accumulator is null || _pendingOperator is null)
        {
            return;
        }

        if (!double.TryParse(Display, out var value))
        {
            return;
        }

        var (result, isError) = CalculatorEngine.TryCalculate(_accumulator.Value, value, _pendingOperator.Value);
        Expression = string.Empty;
        Display = result;
        _isError = isError || result.Equals("Error", StringComparison.OrdinalIgnoreCase);
        _accumulator = _isError || !double.TryParse(result, out var parsed) ? null : parsed;
        _pendingOperator = null;
        _resetInputOnNextDigit = true;
    }

    private void ClearAll()
    {
        _accumulator = null;
        _pendingOperator = null;
        _resetInputOnNextDigit = false;
        _isError = false;
        Expression = string.Empty;
        Display = "0";
    }

    private void ClearEntry()
    {
        if (_isError)
        {
            ClearAll();
            return;
        }

        Display = "0";
    }

    private void ToggleSign()
    {
        if (_isError)
        {
            ClearAll();
            return;
        }

        if (!double.TryParse(Display, out var value))
        {
            return;
        }

        Display = CalculatorEngine.Format(-value);
    }

    private void ApplyPercent()
    {
        if (_isError)
        {
            ClearAll();
            return;
        }

        if (!double.TryParse(Display, out var value))
        {
            return;
        }

        var result = CalculatorEngine.ApplyPercentage(value, _accumulator);
        Display = result;
        _resetInputOnNextDigit = true;
    }

    private void Backspace()
    {
        if (_isError)
        {
            ClearAll();
            return;
        }

        if (_resetInputOnNextDigit)
        {
            Display = "0";
            _resetInputOnNextDigit = false;
            return;
        }

        if (Display.Length > 1)
        {
            Display = Display[..^1];
        }
        else
        {
            Display = "0";
        }
    }

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

