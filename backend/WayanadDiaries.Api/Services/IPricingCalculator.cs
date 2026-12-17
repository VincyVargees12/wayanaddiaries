namespace WayanadDiaries.Api.Services;

public interface IPricingCalculator
{
    /// <summary>
    /// Sums the nightly rate across [checkIn, checkOut), charging the weekend rate
    /// for Friday and Saturday nights and the weekday rate for the rest.
    /// </summary>
    decimal CalculateTotal(decimal weekdayPrice, decimal weekendPrice, DateOnly checkIn, DateOnly checkOut);

    /// <summary>Platform fee is a flat 10% of the total stay price.</summary>
    decimal CalculatePlatformFee(decimal totalAmount);
}

public class PricingCalculator : IPricingCalculator
{
    public const decimal PlatformFeeRate = 0.10m;

    public decimal CalculateTotal(decimal weekdayPrice, decimal weekendPrice, DateOnly checkIn, DateOnly checkOut)
    {
        if (checkOut <= checkIn)
            throw new ArgumentException("Check-out must be after check-in.");

        decimal total = 0m;
        for (var night = checkIn; night < checkOut; night = night.AddDays(1))
        {
            var isWeekendNight = night.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday;
            total += isWeekendNight ? weekendPrice : weekdayPrice;
        }
        return total;
    }

    public decimal CalculatePlatformFee(decimal totalAmount) => Math.Round(totalAmount * PlatformFeeRate, 2);
}
