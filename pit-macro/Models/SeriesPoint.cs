// FILE: Models/SeriesPoint.cs
using System;

namespace pit_macro.Models
{
    /// <summary>
    /// Single observation from any macro series.
    /// Always return Value as double? and AsOf as DateTime? (UTC if possible).
    /// </summary>
    public sealed class SeriesPoint
    {
        public double? Value { get; init; }
        public DateTime? AsOf { get; init; }

        public SeriesPoint() { }

        public SeriesPoint(double? value, DateTime? asOf)
        {
            Value = value;
            AsOf = asOf;
        }
    }
}
