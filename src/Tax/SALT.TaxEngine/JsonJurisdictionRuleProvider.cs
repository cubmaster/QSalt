using SALT.Domain;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace SALT.TaxEngine;

/// <summary>
/// Loads jurisdiction rules from JSON files
/// </summary>
public class JsonJurisdictionRuleProvider : IJurisdictionRuleProvider
{
    private readonly string _rulesBasePath;
    private readonly ILogger<JsonJurisdictionRuleProvider> _logger;
    private readonly Dictionary<Guid, RuleSet> _ruleSetCache = new();

    public JsonJurisdictionRuleProvider(
        string rulesBasePath,
        ILogger<JsonJurisdictionRuleProvider> logger)
    {
        _rulesBasePath = rulesBasePath;
        _logger = logger;
    }

    public async Task<RuleSet> GetRuleSetAsync(Guid ruleSetVersionId, CancellationToken cancellationToken = default)
    {
        // Check cache first
        if (_ruleSetCache.TryGetValue(ruleSetVersionId, out var cachedRuleSet))
        {
            return cachedRuleSet;
        }

        // For now, load a default rule set with the states we have
        // In production, this would load from database based on version ID
        var ruleSet = new RuleSet
        {
            Id = ruleSetVersionId,
            Version = "2024.1.0",
            EffectiveDate = new DateTime(2024, 1, 1),
            StateRules = new Dictionary<StateCode, StateRuleSet>()
        };

        // Load available state rules
        await LoadStateRulesAsync(ruleSet, StateCode.CA, cancellationToken);
        await LoadStateRulesAsync(ruleSet, StateCode.NY, cancellationToken);
        await LoadStateRulesAsync(ruleSet, StateCode.TX, cancellationToken);

        // Cache the rule set
        _ruleSetCache[ruleSetVersionId] = ruleSet;

        return ruleSet;
    }

    public async Task<StateRuleSet> GetStateRulesAsync(
        StateCode state,
        DateTime effectiveDate,
        CancellationToken cancellationToken = default)
    {
        var stateRulesPath = GetStateRulesFilePath(state);

        if (!File.Exists(stateRulesPath))
        {
            _logger.LogWarning("State rules file not found for {State}: {Path}", state, stateRulesPath);
            return CreateDefaultStateRules(state);
        }

        try
        {
            var json = await File.ReadAllTextAsync(stateRulesPath, cancellationToken);
            var stateRules = ParseStateRulesFromJson(json, state);

            _logger.LogInformation("Loaded rules for {State} from {Path}", state, stateRulesPath);
            return stateRules;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading state rules for {State}", state);
            return CreateDefaultStateRules(state);
        }
    }

    private async Task LoadStateRulesAsync(RuleSet ruleSet, StateCode state, CancellationToken cancellationToken)
    {
        try
        {
            var stateRules = await GetStateRulesAsync(state, ruleSet.EffectiveDate, cancellationToken);
            ruleSet.StateRules[state] = stateRules;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load rules for {State}", state);
        }
    }

    private string GetStateRulesFilePath(StateCode state)
    {
        var stateAbbrev = state.ToString();
        return Path.Combine(_rulesBasePath, stateAbbrev, $"{GetStateFullName(state)}Rules.json");
    }

    private string GetStateFullName(StateCode state)
    {
        return state switch
        {
            StateCode.CA => "California",
            StateCode.NY => "NewYork",
            StateCode.TX => "Texas",
            _ => state.ToString()
        };
    }

    private StateRuleSet ParseStateRulesFromJson(string json, StateCode state)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Parse apportionment formula
        var apportionmentFormula = ParseApportionmentFormula(root.GetProperty("apportionmentFormula"));

        // Parse corporate income tax
        var corpTax = root.GetProperty("corporateIncomeTax");
        var taxRate = corpTax.GetProperty("rate").GetDecimal();
        var minimumTax = corpTax.TryGetProperty("minimumTax", out var minTaxProp)
            ? minTaxProp.GetDecimal()
            : 0m;

        // Check for franchise tax (Texas)
        var usesFranchiseTax = corpTax.TryGetProperty("franchiseTax", out var franchiseTaxProp) &&
                               franchiseTaxProp.TryGetProperty("enabled", out var enabledProp) &&
                               enabledProp.GetBoolean();

        var franchiseTaxRate = 0m;
        if (usesFranchiseTax && franchiseTaxProp.TryGetProperty("rates", out var ratesProp))
        {
            franchiseTaxRate = ratesProp.TryGetProperty("other", out var otherRate)
                ? otherRate.GetDecimal()
                : 0.0075m; // Default to 0.75%
        }

        // Parse nexus thresholds
        var nexusThreshold = 0m;
        if (root.TryGetProperty("nexusThresholds", out var nexusThresholds) &&
            nexusThresholds.TryGetProperty("economicNexus", out var economicNexus) &&
            economicNexus.TryGetProperty("revenueThreshold", out var thresholdProp))
        {
            nexusThreshold = thresholdProp.GetDecimal();
        }

        // Parse sales sourcing
        var salesSourcing = SalesSourcingMethod.MarketBased;
        if (root.TryGetProperty("salesSourcing", out var salesSourcingProp) &&
            salesSourcingProp.TryGetProperty("method", out var methodProp))
        {
            var method = methodProp.GetString();
            salesSourcing = method == "MarketBased" ? SalesSourcingMethod.MarketBased : SalesSourcingMethod.CostOfPerformance;
        }

        // Parse throwback/throwout rules
        var hasThrowback = root.TryGetProperty("throwbackRule", out var throwbackProp) &&
                          throwbackProp.TryGetProperty("enabled", out var throwbackEnabled) &&
                          throwbackEnabled.GetBoolean();

        var hasThrowout = root.TryGetProperty("throwoutRule", out var throwoutProp) &&
                         throwoutProp.TryGetProperty("enabled", out var throwoutEnabled) &&
                         throwoutEnabled.GetBoolean();

        // Parse tax adjustments
        var addbacks = ParseTaxAdjustments(root, "taxBaseAdjustments", "addbacks");
        var deductions = ParseTaxAdjustments(root, "taxBaseAdjustments", "deductions");

        // Parse credits
        var credits = ParseTaxCredits(root);

        return new StateRuleSet
        {
            State = state,
            TaxRate = taxRate,
            MinimumTax = minimumTax,
            NexusThreshold = nexusThreshold,
            ApportionmentFormula = apportionmentFormula,
            UsesFranchiseTax = usesFranchiseTax,
            FranchiseTaxRate = franchiseTaxRate,
            SalesSourcing = salesSourcing,
            HasThrowbackRule = hasThrowback,
            HasThrowoutRule = hasThrowout,
            Addbacks = addbacks,
            Deductions = deductions,
            AvailableCredits = credits
        };
    }

    private ApportionmentFormula ParseApportionmentFormula(JsonElement formulaElement)
    {
        var typeStr = formulaElement.GetProperty("type").GetString();
        var formulaType = typeStr switch
        {
            "SingleSales" => FormulaType.SingleSales,
            "ThreeFactor" => FormulaType.ThreeFactor,
            "DoubleWeightedSales" => FormulaType.DoubleWeightedSales,
            _ => FormulaType.Custom
        };

        var formula = new ApportionmentFormula
        {
            Type = formulaType,
            SalesWeight = formulaElement.TryGetProperty("salesWeight", out var salesWeight) ? salesWeight.GetDecimal() : null,
            PropertyWeight = formulaElement.TryGetProperty("propertyWeight", out var propertyWeight) ? propertyWeight.GetDecimal() : null,
            PayrollWeight = formulaElement.TryGetProperty("payrollWeight", out var payrollWeight) ? payrollWeight.GetDecimal() : null,
            ThrowbackRule = false,
            ThrowoutRule = false,
            MarketBasedSourcing = true
        };

        return formula;
    }

    private List<TaxAdjustment> ParseTaxAdjustments(JsonElement root, string sectionName, string arrayName)
    {
        var adjustments = new List<TaxAdjustment>();

        if (!root.TryGetProperty(sectionName, out var section) ||
            !section.TryGetProperty(arrayName, out var arrayProp))
        {
            return adjustments;
        }

        foreach (var item in arrayProp.EnumerateArray())
        {
            adjustments.Add(new TaxAdjustment
            {
                Code = item.TryGetProperty("code", out var code) ? code.GetString() ?? "" : "",
                Name = item.TryGetProperty("name", out var name) ? name.GetString() ?? "" : "",
                Description = item.TryGetProperty("description", out var desc) ? desc.GetString() ?? "" : "",
                RequiresDocumentation = true
            });
        }

        return adjustments;
    }

    private List<TaxCredit> ParseTaxCredits(JsonElement root)
    {
        var credits = new List<TaxCredit>();

        if (!root.TryGetProperty("credits", out var creditsArray))
        {
            return credits;
        }

        foreach (var item in creditsArray.EnumerateArray())
        {
            var credit = new TaxCredit
            {
                Code = item.TryGetProperty("code", out var code) ? code.GetString() ?? "" : "",
                Name = item.TryGetProperty("name", out var name) ? name.GetString() ?? "" : "",
                Description = item.TryGetProperty("description", out var desc) ? desc.GetString() ?? "" : "",
                Rate = item.TryGetProperty("rate", out var rate) ? rate.GetDecimal() : null,
                IsRefundable = item.TryGetProperty("refundable", out var refundable) && refundable.GetBoolean()
            };

            if (item.TryGetProperty("carryforward", out var carryforward))
            {
                if (carryforward.TryGetProperty("years", out var years))
                {
                    var yearsStr = years.GetString();
                    credit.CarryforwardYears = yearsStr == "Unlimited" ? 999 : int.TryParse(yearsStr, out var y) ? y : null;
                }

                if (carryforward.TryGetProperty("carryback", out var carryback))
                {
                    credit.CarrybackYears = carryback.GetInt32();
                }
            }

            credits.Add(credit);
        }

        return credits;
    }

    private StateRuleSet CreateDefaultStateRules(StateCode state)
    {
        _logger.LogWarning("Creating default rules for {State} - rules file not found", state);

        return new StateRuleSet
        {
            State = state,
            TaxRate = 0.05m, // Default 5% rate
            MinimumTax = 0m,
            NexusThreshold = 500000m, // Default $500K threshold
            ApportionmentFormula = new ApportionmentFormula
            {
                Type = FormulaType.SingleSales,
                SalesWeight = 1.0m,
                PropertyWeight = 0m,
                PayrollWeight = 0m,
                ThrowbackRule = false,
                ThrowoutRule = false,
                MarketBasedSourcing = true
            },
            UsesFranchiseTax = false,
            FranchiseTaxRate = 0m,
            SalesSourcing = SalesSourcingMethod.MarketBased,
            HasThrowbackRule = false,
            HasThrowoutRule = false,
            Addbacks = new List<TaxAdjustment>(),
            Deductions = new List<TaxAdjustment>(),
            AvailableCredits = new List<TaxCredit>()
        };
    }
}
