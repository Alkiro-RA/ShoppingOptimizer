(() => {
  const CART_KEY = 'shoppingoptimizer.mock.cart.v1';
  const AUTH_KEY = 'shoppingoptimizer.mock.authenticated';
  const products = [
    {id:'p1',name:'Mleko UHT 3,2%',brand:'Mlekovita · 1 l',category:'Nabiał',code:'5900512980012',emoji:'🥛',price:3.49,offers:4,stock:28},
    {id:'p2',name:'Kawa mielona',brand:'Classic · 500 g',category:'Napoje',code:'5901234500018',emoji:'☕',price:19.90,offers:3,stock:12},
    {id:'p3',name:'Makaron penne',brand:'Pasta · 500 g',category:'Produkty sypkie',code:'5901234500025',emoji:'🍝',price:4.29,offers:5,stock:45},
    {id:'p4',name:'Oliwa z oliwek',brand:'Extra virgin · 1 l',category:'Oleje',code:'5901234500032',emoji:'🫒',price:29.90,offers:2,stock:8},
    {id:'p5',name:'Ser gouda',brand:'Plastry · 250 g',category:'Nabiał',code:'5901234500049',emoji:'🧀',price:8.49,offers:4,stock:16},
    {id:'p6',name:'Pomidory krojone',brand:'Puszka · 400 g',category:'Przetwory',code:'5901234500056',emoji:'🍅',price:3.19,offers:3,stock:0},
    {id:'p7',name:'Płatki owsiane',brand:'Górskie · 500 g',category:'Produkty sypkie',code:'5901234500063',emoji:'🌾',price:5.79,offers:3,stock:22},
    {id:'p8',name:'Czekolada gorzka',brand:'70% kakao · 100 g',category:'Słodycze',code:'5901234500070',emoji:'🍫',price:6.99,offers:4,stock:31}
  ];
  const money = n => new Intl.NumberFormat('pl-PL',{style:'currency',currency:'PLN'}).format(n);
  const getCart = () => { try { return JSON.parse(localStorage.getItem(CART_KEY) || '{}'); } catch { return {}; } };
  const setCart = cart => { localStorage.setItem(CART_KEY,JSON.stringify(cart)); updateBadges(); };
  const totalQty = cart => Object.values(cart).reduce((a,b)=>a+Number(b||0),0);
  const updateBadges = () => document.querySelectorAll('[data-cart-count]').forEach(el=>el.textContent=totalQty(getCart()));
  const toast = msg => { let el=document.querySelector('.toast'); if(!el){el=document.createElement('div');el.className='toast';document.body.appendChild(el);} el.textContent=msg;el.classList.add('show');clearTimeout(window.__toastTimer);window.__toastTimer=setTimeout(()=>el.classList.remove('show'),2800); };
  const productById = id => products.find(p=>p.id===id);
  function renderProducts(){
    const grid=document.querySelector('[data-product-grid]'); if(!grid)return;
    grid.innerHTML=products.map(p=>`<article class="card product-card" data-category="${p.category}"><div class="product-visual"><span class="tag pill ${p.stock?'pill-green':'pill-red'}">${p.stock?'Dostępny':'Brak ofert'}</span><div class="product-emoji">${p.emoji}</div></div><div class="product-body"><div class="product-meta">${p.category} · ${p.brand}</div><div class="product-title">${p.name}</div><div class="product-meta">Kod produktu: ${p.code}</div><div class="price-row"><span class="price">${money(p.price)}</span><span class="price-note">od / szt.</span></div><div class="product-footer"><span class="product-meta">${p.offers} ofert sklepów</span><button class="btn ${p.stock?'btn-primary':'btn-secondary'} btn-small" data-add="${p.id}" ${p.stock?'':'disabled'}>${p.stock?'+ Do koszyka':'Niedostępny'}</button></div></div></article>`).join('');
  }
  function renderCart(){
    const host=document.querySelector('[data-cart-items]');if(!host)return; const cart=getCart();const ids=Object.keys(cart).filter(id=>cart[id]>0);const rows=ids.map(id=>({p:productById(id),qty:Number(cart[id])})).filter(x=>x.p);
    if(!rows.length){host.innerHTML=`<div class="empty"><div class="empty-icon">🛒</div><h3>Twój koszyk jest pusty</h3><p class="muted">Dodaj produkty z katalogu, a następnie znajdź najtańszy wariant zakupów.</p><a class="btn btn-primary" href="catalog.html">Przejdź do katalogu</a></div>`;document.querySelectorAll('[data-cart-total],[data-cart-subtotal]').forEach(e=>e.textContent=money(0));document.querySelectorAll('[data-optimize]').forEach(e=>e.disabled=true);return;}
    host.innerHTML=rows.map(({p,qty})=>`<div class="store-row" style="align-items:center;padding:13px 2px"><div class="item"><div class="item-icon">${p.emoji}</div><div><div class="item-name">${p.name}</div><div class="item-sub">${p.brand}</div></div></div><div class="qty"><button data-qty="${p.id}" data-delta="-1" aria-label="Zmniejsz">−</button><span>${qty}</span><button data-qty="${p.id}" data-delta="1" aria-label="Zwiększ">+</button></div><strong class="mono">${money(p.price*qty)}</strong><button class="btn btn-quiet btn-small" data-remove="${p.id}" aria-label="Usuń">Usuń</button></div>`).join('');
    const subtotal=rows.reduce((s,x)=>s+x.p.price*x.qty,0);document.querySelectorAll('[data-cart-total],[data-cart-subtotal]').forEach(e=>e.textContent=money(subtotal));document.querySelectorAll('[data-cart-quantity]').forEach(e=>e.textContent=totalQty(cart));document.querySelectorAll('[data-optimize]').forEach(e=>e.disabled=false);
  }
  function filterProducts(){const q=(document.querySelector('[data-search]')?.value||'').toLowerCase();const cat=document.querySelector('[data-active-category]')?.dataset.activeCategory||'Wszystkie';document.querySelectorAll('[data-product-grid] .product-card').forEach(el=>{const text=el.textContent.toLowerCase();el.classList.toggle('hide',!(text.includes(q)&&(cat==='Wszystkie'||el.dataset.category===cat)));});}
  document.addEventListener('click',e=>{
    const add=e.target.closest('[data-add]');if(add){const p=productById(add.dataset.add);if(localStorage.getItem(AUTH_KEY)!=='true'){location.href='../auth/login.html?return=../customer/catalog.html';return;}if(!p||p.stock<1){toast('Przepraszamy, brak dostępnej oferty tego produktu.');return;}const cart=getCart();const next=(cart[p.id]||0)+1;if(next>p.stock){toast(`Dostępne maksymalnie ${p.stock} szt.`);return;}cart[p.id]=next;setCart(cart);toast('Dodano produkt do koszyka.');return;}
    const qty=e.target.closest('[data-qty]');if(qty){const cart=getCart(),id=qty.dataset.qty,p=productById(id),next=(cart[id]||0)+Number(qty.dataset.delta);if(next<1){delete cart[id];}else if(p&&next>p.stock){toast(`Dostępne maksymalnie ${p.stock} szt.`);return;}else cart[id]=next;setCart(cart);renderCart();return;}
    const remove=e.target.closest('[data-remove]');if(remove){const cart=getCart();delete cart[remove.dataset.remove];setCart(cart);renderCart();toast('Usunięto produkt z koszyka.');return;}
    const cat=e.target.closest('[data-category-filter]');if(cat){document.querySelectorAll('[data-category-filter]').forEach(x=>x.classList.remove('active'));cat.classList.add('active');document.querySelector('[data-active-category]').dataset.activeCategory=cat.dataset.categoryFilter;filterProducts();return;}
    const mockLogin=e.target.closest('[data-mock-login]');if(mockLogin){localStorage.setItem(AUTH_KEY,'true');const next=new URLSearchParams(location.search).get('return')||'../customer/catalog.html';location.href=next;return;}
    const opt=e.target.closest('[data-optimize]');if(opt){if(localStorage.getItem(AUTH_KEY)!=='true'){location.href='../auth/login.html?return=../customer/cart.html';return;}const cart=getCart();if(!totalQty(cart)){toast('Dodaj produkty do koszyka.');return;}const job={id:'JOB-'+Math.random().toString(36).slice(2,8).toUpperCase(),createdAt:Date.now(),cart,status:'queued'};localStorage.setItem('shoppingoptimizer.mock.job',JSON.stringify(job));location.href='optimization.html';return;}
    const demo=e.target.closest('[data-demo-action]');if(demo){e.preventDefault();toast(demo.dataset.demoAction||'To działanie jest demonstracyjne.');}
  });
  document.addEventListener('input',e=>{if(e.target.matches('[data-search]'))filterProducts();});
  const cartCount=totalQty(getCart());document.querySelectorAll('[data-cart-count]').forEach(el=>el.textContent=cartCount);
  renderProducts();renderCart();
  const jobPage=document.querySelector('[data-job-page]');if(jobPage){let job;try{job=JSON.parse(localStorage.getItem('shoppingoptimizer.mock.job')||'null')}catch{};const status=jobPage.querySelector('[data-job-status]');const complete=jobPage.querySelector('[data-job-complete]');const start=Date.now();if(job){job.status='running';localStorage.setItem('shoppingoptimizer.mock.job',JSON.stringify(job));setTimeout(()=>{if(status){status.textContent='Optymalizacja zakończona';}const badge=jobPage.querySelector('[data-job-badge]');if(badge){badge.textContent='Zakończono';badge.className='pill pill-green';}const progress=jobPage.querySelector('[data-job-progress]');if(progress)progress.classList.add('hide');if(complete)complete.classList.remove('hide');const elapsed=((Date.now()-start)/1000).toFixed(2);job.status='completed';job.elapsed=elapsed;localStorage.setItem('shoppingoptimizer.mock.job',JSON.stringify(job));},3600);}else{if(status)status.textContent='Brak aktywnego zadania demonstracyjnego';const progress=jobPage.querySelector('[data-job-progress]');if(progress)progress.classList.add('hide');const badge=jobPage.querySelector('[data-job-badge]');if(badge){badge.textContent='Brak zadania';badge.className='pill';}}}
})();

// Delivery-rule editor demo: open a focused modal, preview the condition and update the mock card.
(() => {
  const dialog = document.querySelector('#ruleEditorDialog');
  if (!dialog) return;

  const form = document.querySelector('#ruleEditorForm');
  const typeField = form.elements.namedItem('conditionType');
  const categoryField = form.elements.namedItem('category');
  const operatorField = form.elements.namedItem('operator');
  const valueField = form.elements.namedItem('value');
  const nameField = form.elements.namedItem('name');
  const costField = form.elements.namedItem('cost');
  const priorityField = form.elements.namedItem('priority');
  const activeField = form.elements.namedItem('active');
  const categoryWrap = dialog.querySelector('[data-category-field]');
  const thresholdWrap = dialog.querySelector('[data-threshold-fields]');
  const preview = dialog.querySelector('[data-condition-preview]');
  const money = value => new Intl.NumberFormat('pl-PL', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
  }).format(Number(value || 0));
  let editedButton = null;
  const notify = message => {
    let el = document.querySelector('.toast');
    if (!el) {
      el = document.createElement('div');
      el.className = 'toast';
      document.body.appendChild(el);
    }
    el.textContent = message;
    el.classList.add('show');
    clearTimeout(window.__toastTimer);
    window.__toastTimer = setTimeout(() => el.classList.remove('show'), 2800);
  };

  const operatorLabel = value => ({
    GreaterThanOrEqual: '≥',
    GreaterThan: '>',
    LessThanOrEqual: '≤',
    LessThan: '<',
    Equal: '='
  }[value] || '≥');

  function updateConditionPreview() {
    const type = typeField.value;
    if (type === 'Always') {
      preview.textContent = 'Reguła domyślna — zawsze pasuje do zamówienia w tym sklepie.';
      categoryWrap.classList.add('hide');
      thresholdWrap.classList.add('hide');
      categoryField.required = false;
      operatorField.required = false;
      valueField.required = false;
      return;
    }

    categoryWrap.classList.toggle('hide', type !== 'CategoryOrderValue');
    thresholdWrap.classList.remove('hide');
    categoryField.required = type === 'CategoryOrderValue';
    operatorField.required = true;
    valueField.required = true;
    const comparison = `${operatorLabel(operatorField.value)} ${money(valueField.value)} zł`;
    preview.textContent = type === 'CategoryOrderValue'
      ? `Wartość produktów z kategorii „${categoryField.value}” przypisanych do tego sklepu musi wynosić ${comparison}.`
      : `Wartość wszystkich produktów przypisanych do tego sklepu musi wynosić ${comparison}.`;
  }

  document.addEventListener('click', event => {
    const edit = event.target.closest('[data-edit-rule]');
    if (edit) {
      editedButton = edit;
      const section = edit.closest('[data-store-name]');
      const card = edit.closest('[data-rule-card]');
      const ruleId = edit.dataset.ruleId;
      dialog.querySelector('[data-dialog-rule-id]').textContent = ruleId;
      dialog.querySelector('#ruleStore').value = section?.dataset.storeName || '—';
      nameField.value = edit.dataset.ruleName || '';
      typeField.value = edit.dataset.ruleType || 'Always';
      categoryField.value = edit.dataset.ruleCategory || 'Elektronika';
      operatorField.value = edit.dataset.ruleOperator || 'GreaterThanOrEqual';
      valueField.value = edit.dataset.ruleValue || '0';
      costField.value = edit.dataset.ruleCost || '0';
      priorityField.value = edit.dataset.rulePriority || '0';
      activeField.checked = edit.dataset.ruleActive !== 'false';
      dialog.querySelector('#ruleDialogTitle').textContent = `Edytuj regułę: ${edit.dataset.ruleName || ''}`;
      updateConditionPreview();
      if (typeof dialog.showModal === 'function') dialog.showModal();
      else notify('Ta przeglądarka nie obsługuje okien dialogowych.');
      return;
    }

    if (event.target.closest('[data-dialog-close]')) {
      dialog.close();
    }
  });

  [typeField, categoryField, operatorField, valueField].forEach(field => {
    field.addEventListener('input', updateConditionPreview);
    field.addEventListener('change', updateConditionPreview);
  });

  dialog.addEventListener('click', event => {
    if (event.target === dialog) dialog.close();
  });

  form.addEventListener('submit', event => {
    event.preventDefault();
    if (!form.reportValidity() || !editedButton) return;

    const type = typeField.value;
    const ruleId = editedButton.dataset.ruleId;
    const cost = Number(costField.value);
    const priority = Number(priorityField.value);
    const active = activeField.checked;
    const operator = operatorField.value;
    const value = Number(valueField.value || 0);
    const category = type === 'CategoryOrderValue' ? categoryField.value : '';
    let conditionText = 'Warunek: zawsze (reguła domyślna)';

    if (type === 'StoreOrderValue') {
      conditionText = `Warunek: wartość zamówienia w sklepie ${operatorLabel(operator)} ${money(value)} zł`;
    } else if (type === 'CategoryOrderValue') {
      conditionText = `Warunek: wartość kategorii „${category}” w sklepie ${operatorLabel(operator)} ${money(value)} zł`;
    }

    const card = editedButton.closest('[data-rule-card]');
    card.querySelector('[data-rule-name]').textContent = nameField.value.trim();
    card.querySelector('[data-rule-condition]').textContent = conditionText;
    card.querySelector('[data-rule-detail]').textContent = `Koszt: ${money(cost)} zł · ID: ${ruleId}`;
    card.querySelector('[data-rule-priority]').textContent = String(priority);
    const status = card.querySelector('[data-rule-status]');
    status.textContent = active ? 'Aktywna' : 'Nieaktywna';
    status.className = active ? 'pill pill-green' : 'pill pill-amber';

    Object.assign(editedButton.dataset, {
      ruleName: nameField.value.trim(),
      ruleType: type,
      ruleOperator: operator,
      ruleValue: String(value),
      ruleCategory: category,
      ruleCost: String(cost),
      rulePriority: String(priority),
      ruleActive: String(active)
    });

    dialog.close();
    notify('Zaktualizowano regułę w podglądzie.');
  });
})();

