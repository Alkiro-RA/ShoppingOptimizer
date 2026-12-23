namespace ShoppingOptimizer.Domain;

public enum DeliveryConditionType
{
    Always,
    StoreOrderValue,
    CategoryOrderValue
}

public enum ComparisonOperator
{
    GreaterThan,
    GreaterThanOrEqual,
    Equal,
    LessThan,
    LessThanOrEqual
}

public sealed class DeliveryRule
{
    private DeliveryRule() { }

    public DeliveryRule(
        string ruleCode,
        Store store,
        string name,
        decimal deliveryCost,
        int priority,
        bool isActive,
        DeliveryConditionType conditionType,
        ComparisonOperator? @operator = null,
        decimal? value = null,
        Category? category = null)
    {
        RuleCode = DomainGuard.Code(ruleCode, nameof(ruleCode));
        Store = store ?? throw new ArgumentNullException(nameof(store));
        Set(name, deliveryCost, priority, isActive, conditionType, @operator, value, category);
    }

    public int Id { get; private set; }
    public string RuleCode { get; private set; } = string.Empty;
    public int StoreId { get; private set; }
    public Store Store { get; private set; } = null!;
    public string Name { get; private set; } = string.Empty;
    public decimal DeliveryCost { get; private set; }
    public int Priority { get; private set; }
    public bool IsActive { get; private set; }
    public DeliveryConditionType ConditionType { get; private set; }
    public ComparisonOperator? Operator { get; private set; }
    public decimal? Value { get; private set; }
    public int? CategoryId { get; private set; }
    public Category? Category { get; private set; }

    public void Edit(
        string name,
        decimal deliveryCost,
        int priority,
        bool isActive,
        DeliveryConditionType conditionType,
        ComparisonOperator? @operator = null,
        decimal? value = null,
        Category? category = null) =>
        Set(name, deliveryCost, priority, isActive, conditionType, @operator, value, category);

    private void Set(
        string name,
        decimal deliveryCost,
        int priority,
        bool isActive,
        DeliveryConditionType conditionType,
        ComparisonOperator? @operator,
        decimal? value,
        Category? category)
    {
        if (deliveryCost < 0) throw new ArgumentOutOfRangeException(nameof(deliveryCost));
        var validCondition = conditionType switch
        {
            DeliveryConditionType.Always => @operator is null && value is null && category is null,
            DeliveryConditionType.StoreOrderValue => @operator is not null && value is not null && category is null,
            DeliveryConditionType.CategoryOrderValue => @operator is not null && value is not null && category is not null,
            _ => false
        };
        if (!validCondition) throw new ArgumentException("Pola warunku dostawy są niespójne.", nameof(conditionType));

        Name = DomainGuard.Name(name, nameof(name));
        DeliveryCost = deliveryCost;
        Priority = priority;
        IsActive = isActive;
        ConditionType = conditionType;
        Operator = @operator;
        Value = value;
        Category = category;
        CategoryId = category?.Id;
    }
}

public static class DeliveryRuleSetValidator
{
    public static void ValidateForStore(IEnumerable<DeliveryRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var active = rules.Where(rule => rule.IsActive).ToArray();
        if (active.Length == 0)
        {
            throw new InvalidOperationException("Sklep musi mieć co najmniej jedną aktywną regułę dostawy.");
        }

        var defaults = active.Where(rule => rule.ConditionType == DeliveryConditionType.Always).ToArray();
        if (defaults.Length == 0)
        {
            throw new InvalidOperationException("Sklep musi mieć aktywną regułę domyślną Always.");
        }

        var nonDefaultRules = active.Where(rule => rule.ConditionType != DeliveryConditionType.Always).ToArray();
        if (nonDefaultRules.Any(rule => defaults.Any(defaultRule => defaultRule.Priority >= rule.Priority)))
        {
            throw new InvalidOperationException("Aktywna reguła Always musi mieć niższy priorytet niż pozostałe reguły sklepu.");
        }
    }
}
