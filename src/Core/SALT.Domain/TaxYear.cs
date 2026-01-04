namespace SALT.Domain;

/// <summary>
/// Represents a tax year period for tax calculations
/// </summary>
public class TaxYear
{
    public int Year { get; set; }
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    public bool IsShortYear { get; set; }

    public static TaxYear FromCalendarYear(int year)
    {
        return new TaxYear
        {
            Year = year,
            Start = new DateOnly(year, 1, 1),
            End = new DateOnly(year, 12, 31),
            IsShortYear = false
        };
    }

    public static TaxYear FromFiscalYear(int year, int fiscalYearEndMonth)
    {
        var startYear = fiscalYearEndMonth <= 6 ? year - 1 : year;
        return new TaxYear
        {
            Year = year,
            Start = new DateOnly(startYear, fiscalYearEndMonth + 1, 1),
            End = new DateOnly(year, fiscalYearEndMonth, DateTime.DaysInMonth(year, fiscalYearEndMonth)),
            IsShortYear = false
        };
    }
}
