using System;
using System.Globalization;

namespace CalculatorApp.Models;

/// <summary>
/// Performs pure calculator operations without any UI concerns.
/// </summary>
public static class CalculatorEngine
{
    private const string ErrorText = "Error";

    /// <summary>
    /// Tries to perform a binary arithmetic operation.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <param name="op">The operator symbol.</param>
    /// <returns>A tuple containing the result text and an error flag.</returns>
    public static (string Result, bool IsError) TryCalculate(double left, double right, char op) =>
        op switch
        {
            '+' => (Format(left + right), false),
            '-' => (Format(left - right), false),
            '×' or '*' => (Format(left * right), false),
            '÷' or '/' => Math.Abs(right) < double.Epsilon
                ? (ErrorText, true)
                : (Format(left / right), false),
            _ => (Format(right), false)
        };

    /// <summary>
    /// Applies a percentage operation to the given value relative to the current total.
    /// </summary>
    /// <param name="currentValue">The current value.</param>
    /// <param name="total">The running total, if any.</param>
    /// <returns>The formatted percentage value.</returns>
    public static string ApplyPercentage(double currentValue, double? total)
    {
        var baseValue = total ?? 0d;
        var percentage = baseValue * (currentValue / 100d);
        return Format(percentage);
    }

    /// <summary>
    /// Formats a numeric value for display.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>A culture-aware string representation.</returns>
    public static string Format(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return ErrorText;
        }

        var text = value.ToString("G15", CultureInfo.CurrentCulture);
        return text.TrimEnd('0').TrimEnd(CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator.ToCharArray());
    }
}

