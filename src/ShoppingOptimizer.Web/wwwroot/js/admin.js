(() => {
    const dialog = document.querySelector("#rule-editor");
    if (!dialog) return;
    const fields = {
        store: document.querySelector("#rule-store"),
        code: document.querySelector("#rule-code"),
        name: document.querySelector("#rule-name"),
        cost: document.querySelector("#rule-cost"),
        priority: document.querySelector("#rule-priority"),
        active: document.querySelector("#rule-active"),
        condition: document.querySelector("#rule-condition"),
        operator: document.querySelector("#rule-operator"),
        value: document.querySelector("#rule-value"),
        category: document.querySelector("#rule-category")
    };
    document.querySelectorAll("[data-edit-rule]").forEach(button => button.addEventListener("click", () => {
        const rule = button.dataset;
        fields.store.value = rule.storeCode;
        fields.code.value = rule.ruleCode;
        fields.name.value = rule.name;
        fields.cost.value = rule.cost;
        fields.priority.value = rule.priority;
        fields.active.checked = rule.active === "true";
        fields.condition.value = rule.condition;
        fields.operator.value = rule.operator || "";
        fields.value.value = rule.value || "";
        fields.category.value = rule.category || "";
        updateConditionFields();
        dialog.showModal();
    }));
    document.querySelectorAll("[data-close-rule]").forEach(button => button.addEventListener("click", () => dialog.close()));
    fields.condition.addEventListener("change", updateConditionFields);

    function updateConditionFields() {
        const condition = fields.condition.value;
        const usesValue = condition !== "Always";
        fields.operator.disabled = !usesValue;
        fields.value.disabled = !usesValue;
        fields.category.disabled = condition !== "CategoryOrderValue";
        if (!usesValue) { fields.operator.value = ""; fields.value.value = ""; }
        if (condition !== "CategoryOrderValue") fields.category.value = "";
    }
})();
