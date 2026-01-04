namespace SALT.Domain;

/// <summary>
/// Represents the apportionment factors (revenue, property, payroll) for a specific state
/// </summary>
public class StateFactor
{
    public Guid Id { get; set; }
    public Guid TaxCaseId { get; set; }
    public StateCode State { get; set; }

    // Apportionment factors
    public decimal Revenue { get; set; }
    public decimal Property { get; set; }
    public decimal Payroll { get; set; }

    // Nexus information
    public bool HasNexus { get; set; }
    public NexusType NexusType { get; set; }
    public decimal ThresholdMetric { get; set; } // e.g., revenue amount for economic nexus

    public DateTime? NexusEstablishedDate { get; set; }
    public bool IsRegistered { get; set; }
}

/// <summary>
/// Type of nexus (tax connection) with a state
/// </summary>
public enum NexusType
{
    None,
    Physical,        // Property, employees, inventory in state
    Economic,        // Sales exceed threshold (post-Wayfair)
    Both            // Both physical and economic nexus
}

/// <summary>
/// US State codes
/// </summary>
public enum StateCode
{
    AL, AK, AZ, AR, CA, CO, CT, DE, FL, GA,
    HI, ID, IL, IN, IA, KS, KY, LA, ME, MD,
    MA, MI, MN, MS, MO, MT, NE, NV, NH, NJ,
    NM, NY, NC, ND, OH, OK, OR, PA, RI, SC,
    SD, TN, TX, UT, VT, VA, WA, WV, WI, WY,
    DC // District of Columbia
}
