(() => {
    const userScope = document.body.dataset.cartOwner || "anonymous";
    const cartKey = `shoppingOptimizerCart:${userScope}`;
    const jobKey = `shoppingOptimizerJobId:${userScope}`;
    const emptyCart = () => ({ version: 1, items: [] });
    let toastTimer;
    let cartRenderVersion = 0;
    const readCart = () => {
        try {
            const value = JSON.parse(localStorage.getItem(cartKey) || "null");
            if (!value || value.version !== 1 || !Array.isArray(value.items)) return emptyCart();
            return { version: 1, items: value.items.filter(item => Number.isInteger(item.productId) && item.productId > 0 && Number.isInteger(item.quantity) && item.quantity >= 1) };
        } catch { return emptyCart(); }
    };
    const writeCart = cart => localStorage.setItem(cartKey, JSON.stringify(cart));
    const money = value => new Intl.NumberFormat("pl-PL", { style: "currency", currency: "PLN" }).format(value);
    const showMessage = message => {
        const element = document.querySelector("[data-cart-message]") || document.querySelector(".toast");
        if (!element) return;
        element.textContent = message;
        if (element.classList.contains("toast")) {
            element.classList.add("show");
            window.clearTimeout(toastTimer);
            toastTimer = window.setTimeout(() => element.classList.remove("show"), 2800);
        } else {
            element.style.display = "block";
        }
    };

    document.querySelectorAll("[data-add-product]").forEach(button => button.addEventListener("click", () => {
        const productId = Number(button.dataset.addProduct);
        const cart = readCart();
        const current = cart.items.find(item => item.productId === productId);
        const nextQuantity = (current?.quantity || 0) + 1;
        if (nextQuantity > Number(button.dataset.productAvailable)) {
            showMessage("Nie można dodać kolejnej sztuki. Zachowano obecną ilość w koszyku.");
            return;
        }
        if (current) current.quantity++;
        else cart.items.push({ productId, quantity: 1 });
        writeCart(cart);
        showMessage(`Dodano do koszyka: ${button.dataset.productName || "produkt"} (${nextQuantity} szt.).`);
    }));

    const itemsHost = document.querySelector("[data-cart-items]");
    const clearButton = document.querySelector("[data-clear-cart]");
    if (clearButton) clearButton.addEventListener("click", () => {
        const cart = readCart();
        if (cart.items.length === 0) return;
        writeCart(emptyCart());
        renderCart();
        showMessage("Koszyk został wyczyszczony.");
    });
    if (itemsHost) renderCart();

    async function renderCart() {
        const renderVersion = ++cartRenderVersion;
        const cart = readCart();
        const [count] = document.querySelectorAll("[data-cart-count]");
        if (count) count.textContent = `${cart.items.reduce((sum, item) => sum + item.quantity, 0)} szt.`;
        if (clearButton) clearButton.disabled = cart.items.length === 0;
        if (cart.items.length === 0) {
            document.querySelectorAll("[data-cart-subtotal], [data-cart-delivery], [data-cart-total]").forEach(element => element.textContent = money(0));
            itemsHost.innerHTML = '<div class="empty"><div class="empty-icon">🛒</div><strong>Koszyk jest pusty</strong><p><a href="/">Przejdź do katalogu</a></p></div>';
            return;
        }

        try {
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
            const response = await fetch("/api/cart/estimate", {
                method: "POST",
                headers: { "Content-Type": "application/json", Accept: "application/json", RequestVerificationToken: token || "" },
                body: JSON.stringify({ items: cart.items })
            });
            const estimate = await response.json();
            if (!response.ok) throw new Error(estimate.message || "Nie udało się obliczyć szacunku koszyka.");
            if (renderVersion !== cartRenderVersion) return;
            const byId = new Map(estimate.items.map(item => [item.productId, item]));
            document.querySelector("[data-cart-subtotal]").textContent = money(estimate.productTotal);
            document.querySelector("[data-cart-delivery]").textContent = money(estimate.deliveryUpperBound);
            document.querySelector("[data-cart-total]").textContent = money(estimate.totalUpperBound);
            itemsHost.replaceChildren();
            for (const item of cart.items) {
                const product = byId.get(item.productId);
                const row = document.createElement("div");
                row.className = "cart-item-row";
                const details = document.createElement("div");
                details.className = "cart-item-details";
                const title = document.createElement("span");
                title.className = "cart-item-name";
                title.textContent = product ? product.productName : "Produkt niedostępny w katalogu";
                const price = Number(product?.averageUnitPrice) || 0;
                const unit = document.createElement("span");
                unit.className = "cart-item-unit";
                unit.textContent = `${money(price)} za sztukę`;
                const lineTotal = document.createElement("strong");
                lineTotal.className = "cart-item-total";
                lineTotal.textContent = money(product?.lineTotal || 0);
                details.append(title, unit, lineTotal);
                const controls = document.createElement("span");
                controls.className = "cart-item-controls";
                const input = document.createElement("input");
                input.className = "input cart-quantity";
                input.type = "number";
                input.min = "1";
                input.max = String(product?.availableQuantity || 1);
                input.value = String(item.quantity);
                input.setAttribute("aria-label", `Ilość ${product?.name || "produktu"}`);
                input.addEventListener("change", () => {
                    const quantity = Number(input.value);
                    const latest = readCart();
                    const target = latest.items.find(candidate => candidate.productId === item.productId);
                    if (!target) return;
                    if (!Number.isInteger(quantity) || quantity < 1 || quantity > Number(input.max)) {
                        input.value = String(target.quantity);
                        showMessage("Podana ilość jest nieprawidłowa lub przekracza dostępny stan. Zachowano poprzednią ilość.");
                        return;
                    }
                    target.quantity = quantity;
                    writeCart(latest);
                    renderCart();
                });
                const remove = document.createElement("button");
                remove.className = "btn btn-danger btn-small";
                remove.type = "button";
                remove.textContent = "Usuń";
                remove.addEventListener("click", () => {
                    const latest = readCart();
                    latest.items = latest.items.filter(candidate => candidate.productId !== item.productId);
                    writeCart(latest);
                    renderCart();
                });
                controls.append(input, remove);
                row.append(details, controls);
                itemsHost.append(row);
            }
        } catch (error) {
            if (renderVersion !== cartRenderVersion) return;
            showMessage(error.message);
        }
    }

    const optimizeButton = document.querySelector("[data-optimize]");
    if (optimizeButton) optimizeButton.addEventListener("click", async () => {
        const cart = readCart();
        if (!cart.items.length) { showMessage("Dodaj produkty do koszyka przed optymalizacją."); return; }
        optimizeButton.disabled = true;
        try {
            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
            const response = await fetch("/api/optimization/jobs", {
                method: "POST",
                headers: { "Content-Type": "application/json", "RequestVerificationToken": token || "" },
                body: JSON.stringify({ items: cart.items })
            });
            const data = await response.json();
            if (!response.ok) throw new Error(data.message || "Nie udało się uruchomić optymalizacji.");
            localStorage.setItem(jobKey, data.id);
            window.location.assign(`/Optimization?jobId=${encodeURIComponent(data.id)}`);
        } catch (error) {
            showMessage(error.message);
            optimizeButton.disabled = false;
        }
    });

    if (window.optimizationJobId) pollJob(window.optimizationJobId);

    async function pollJob(jobId) {
        const state = document.querySelector("[data-job-state]");
        const resultHost = document.querySelector("[data-job-result]");
        const errorHost = document.querySelector("[data-job-error]");
        if (!state || !resultHost || !errorHost || !jobId) return;
        try {
            const response = await fetch(`/api/optimization/jobs/${encodeURIComponent(jobId)}`);
            if (!response.ok) throw new Error("Nie można odczytać tego zadania. Może być niedostępne po restarcie serwera.");
            const job = await response.json();
            if (job.status === "queued" || job.status === "running") {
                state.textContent = job.status === "queued" ? "Zadanie oczekuje na obliczenia…" : "Obliczam najtańszy wariant…";
                window.setTimeout(() => pollJob(jobId), 1000);
            } else if (job.status === "failed") {
                state.textContent = "Nie udało się obliczyć rozwiązania.";
                errorHost.hidden = false;
                errorHost.textContent = job.error || "Wystąpił błąd podczas obliczeń.";
            } else {
                state.textContent = `Obliczenia zakończone w ${Number(job.result.elapsedSeconds).toFixed(3)} s.`;
                renderResult(resultHost, job.result);
                resultHost.hidden = false;
            }
        } catch (error) {
            state.textContent = "Nie można wyświetlić wyniku.";
            errorHost.hidden = false;
            errorHost.textContent = error.message;
        }
    }

    function renderResult(host, result) {
        host.replaceChildren();
        const summary = document.createElement("div");
        summary.className = "stats";
        for (const [label, value] of [["Produkty", money(result.productTotal)], ["Dostawa", money(result.deliveryTotal)], ["Razem", money(result.totalCost)], ["Sklepy", String(result.storeCount)]]) {
            const card = document.createElement("div");
            card.className = "muted-card";
            const title = document.createElement("div"); title.className = "stat-label"; title.textContent = label;
            const total = document.createElement("div"); total.className = "stat-value"; total.textContent = value;
            card.append(title, total); summary.append(card);
        }
        host.append(summary);
        for (const store of result.stores) {
            const section = document.createElement("section"); section.className = "store-block";
            const heading = document.createElement("div"); heading.className = "store-head";
            const name = document.createElement("strong"); name.textContent = store.storeName;
            const total = document.createElement("span"); total.textContent = money(store.productTotal + store.deliveryCost);
            heading.append(name, total); section.append(heading);
            for (const item of store.items) {
                const row = document.createElement("div"); row.className = "store-row";
                row.textContent = `${item.productCode}: ${item.quantity} × ${money(item.unitPrice)} = ${money(item.lineTotal)}`;
                section.append(row);
            }
            const shipping = document.createElement("div"); shipping.className = "store-row";
            shipping.textContent = `Dostawa: ${store.deliveryRuleName} · ${money(store.deliveryCost)}`;
            section.append(shipping); host.append(section);
        }
    }
})();
