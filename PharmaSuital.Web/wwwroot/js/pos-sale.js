// ============================================================================
// PHARMASUITAL POS - IMPROVED USER FLOW
// File: wwwroot/js/pos-sale.js
// ============================================================================

let cart = [];
let products = [];
let selectedLocationId = null;
let currentStep = 1;

// Get the base path correctly (handles IIS application paths)
function getBasePath() {
    const pathname = window.location.pathname;

    // If we're at root, return empty string
    if (pathname === '/' || pathname === '') return '';

    // Split the path into segments
    const segments = pathname.split('/').filter(segment => segment);

    // If we're in a specific page like /Sales/Create, we need to get the app root
    // In IIS: /APPNAME/Sales/Create -> we need /APPNAME/
    // In development: /Sales/Create -> we need /

    // First segment is usually the application name in IIS
    if (segments.length > 0) {
        // Check if this looks like a controller/action (common patterns)
        const controllerNames = ['Sales', 'Products', 'Clients', 'Reports', 'Admin'];
        const isController = controllerNames.some(name =>
            segments[0].toLowerCase() === name.toLowerCase()
        );

        // If first segment is a controller, we're at root
        // If not, it's likely an application name
        if (!isController) {
            return '/' + segments[0] + '/';
        }
    }

    return '/';
}

// Use this instead of your current baseUrl calculation
const baseUrl = window.location.origin + getBasePath();
console.log('Base URL:', baseUrl);


// ============================================================================
// STEP NAVIGATION
// ============================================================================
function goToStep(step) {
    // Validate before moving forward
    if (step === 2 && !selectedLocationId) {
        alert('Please select a location first!');
        return;
    }

    if (step === 3 && cart.length === 0) {
        alert('Please add at least one product to cart!');
        return;
    }

    // Hide all cards
    $('#locationClientCard, #productCard, #paymentCard').hide();

    // Show selected step card
    if (step === 1) $('#locationClientCard').fadeIn();
    if (step === 2) $('#productCard').fadeIn();
    if (step === 3) $('#paymentCard').fadeIn();

    // Update step indicators
    $('.step').removeClass('active completed');
    for (let i = 1; i <= 3; i++) {
        if (i < step) $('#step' + i).addClass('completed');
        if (i === step) $('#step' + i).addClass('active');
    }

    currentStep = step;

    // Auto-focus search on step 2
    if (step === 2) {
        setTimeout(() => $('#searchProduct').focus(), 300);
    }
}

// ============================================================================
// INITIALIZATION
// ============================================================================
$(document).ready(function () {
    updateTotals();

    // Location change handler
    $('#locationId').change(function () {
        selectedLocationId = $(this).val();
        if (selectedLocationId) {
            loadProducts();
            $(this).removeClass('is-invalid').addClass('is-valid');
        }
    });

    // Payment method change
    $('input[name="paymentMethodRadio"]').change(function () {
        const method = $(this).val();
        $('#paymentReferenceDiv').toggle(method !== 'Cash');
        $('#loanOptions').toggle(method === 'Loan');

        if (method === 'Loan' && !$('#clientSelect').val()) {
            alert('Loan payment requires a registered client!');
            $('#radioCash').prop('checked', true).trigger('change');
        }
    });

    // Prescription toggle
    $('#hasPrescription').change(function () {
        $('#prescriptionFields').toggle(this.checked);
    });
});

// ============================================================================
// LOAD PRODUCTS FROM API
// ============================================================================
function loadProducts() {
    let url = baseUrl + 'api/Api/SearchProducts';
    console.log(url);
    $.ajax({
        url: url,
        method: 'GET',
        data: { term: '' },
        success: function (data) {
            products = data;
            console.log(`✓ Loaded ${products.length} products`);
        },
        error: function () {
            alert('Failed to load products. Please refresh the page.');
        }
    });
}

// ============================================================================
// PRODUCT SEARCH
// ============================================================================
let searchTimeout;
$('#searchProduct').on('input', function () {
    const term = $(this).val().trim();

    if (term.length < 2) {
        $('#searchResults').hide();
        return;
    }

    clearTimeout(searchTimeout);
    searchTimeout = setTimeout(() => searchProductsAPI(term), 300);
});

function searchProductsAPI(term) {
    $('#searchResults').html('<div class="text-center p-3"><div class="spinner-border spinner-border-sm"></div> Searching...</div>').show();
    url =  baseUrl + 'api/Api/SearchProducts';
    console.log(url);
    $.ajax({
        url: url,       
        method: 'GET',
        data: {
            term: term, 
            locationId: selectedLocationId  // Pass location ID

        },
        success: function (results) {
            if (results.length === 0) {
                $('#searchResults').html('<div class="alert alert-warning m-2">No products found</div>');
                return;
            }

            let html = '<div class="list-group">';
                    results.forEach(product => {
                                const stock = product.stock;
                
                                const stockBadge = stock > 0
                                    ? `<span class="badge bg-success">${stock} in stock</span>`
                                    : `<span class="badge bg-danger">Out of stock</span>`;
                
                                html += `
                        <button class="list-group-item list-group-item-action ${stock === 0 ? 'disabled' : ''}" 
                                onclick='addToCartQuick(${JSON.stringify(product)}, ${stock})'>
                            <div class="d-flex justify-content-between align-items-center">
                                <div>
                                    <strong>${product.name}</strong><br>
                                    <small class="text-muted">${product.genericName || 'N/A'} | ${product.sku}</small>
                                </div>
                                <div class="text-end">
                                    ${stockBadge}<br>
                                    <strong class="text-success">$${product.sellingPrice.toFixed(2)}</strong>
                                </div>
                            </div>
                        </button>
                    `;
                            });
                            $('#searchResults').html(html);
                            html += '</div>';
            $('#searchResults').html(html);
        },
        error: function () {
            $('#searchResults').html('<div class="alert alert-danger m-2">Search failed</div>');
        }
    });
}



// ============================================================================
// CART MANAGEMENT
// ============================================================================
function addToCartQuick(product, stock) {
    if (stock === 0) return;

    const existingItem = cart.find(item => item.productId === product.id);

    if (existingItem) {
        if (existingItem.quantity >= stock) {
            alert('Cannot add more than available stock!');
            return;
        }
        existingItem.quantity++;
    } else {
        cart.push({
            productId: product.id,
            productName: product.name,
            genericName: product.genericName,
            unitPrice: product.sellingPrice,
            quantity: 1,
            discount: 0,
            availableStock: stock
        });
    }

    updateCartDisplay();
    $('#searchProduct').val('');
    $('#searchResults').hide();
}

function updateCartDisplay() {
    const $cartItems = $('#cartItems');
    const $emptyCart = $('#emptyCart');

    if (cart.length === 0) {
        $emptyCart.show();
        $cartItems.empty();
        $('#cartCount').text('0 items');
        $('#continueToPayment, #checkoutBtn').prop('disabled', true);
        return;
    }

    $emptyCart.hide();
    $('#cartCount').text(`${cart.length} item${cart.length > 1 ? 's' : ''}`);
    $('#continueToPayment, #checkoutBtn').prop('disabled', false);

    let html = '<table class="table table-sm">';
    html += `
        <thead class="table-light">
            <tr>
                <th>Product</th>
                <th width="100">Qty</th>
                <th width="80">Price</th>
                <th width="40"></th>
            </tr>
        </thead>
        <tbody>
    `;

    cart.forEach((item, index) => {
        const total = (item.unitPrice * item.quantity) - item.discount;
        html += `
            <tr>
                <td>
                    <strong>${item.productName}</strong><br>
                    <small class="text-muted">${item.genericName || ''}</small>
                </td>
                <td>
                    <div class="btn-group btn-group-sm">
                        <button class="btn btn-outline-secondary" onclick="updateQuantity(${index}, -1)">-</button>
                        <input type="number" class="form-control form-control-sm text-center" 
                               value="${item.quantity}" min="1" max="${item.availableStock}"
                               onchange="changeQuantity(${index}, this.value)" style="width:50px;">
                        <button class="btn btn-outline-secondary" onclick="updateQuantity(${index}, 1)">+</button>
                    </div>
                </td>
                <td class="text-end">
                    <strong>$${total.toFixed(2)}</strong><br>
                    <small class="text-muted">@$${item.unitPrice.toFixed(2)}</small>
                </td>
                <td>
                    <button class="btn btn-sm btn-outline-danger" onclick="removeFromCart(${index})">
                        <i class="bi bi-trash"></i>
                    </button>
                </td>
            </tr>
        `;
    });

    html += '</tbody></table>';
    $cartItems.html(html);
    updateTotals();
}

function updateQuantity(index, change) {
    const newQty = cart[index].quantity + change;
    if (newQty < 1 || newQty > cart[index].availableStock) return;
    cart[index].quantity = newQty;
    updateCartDisplay();
}

function changeQuantity(index, value) {
    const qty = parseInt(value);
    if (isNaN(qty) || qty < 1) {
        cart[index].quantity = 1;
    } else if (qty > cart[index].availableStock) {
        cart[index].quantity = cart[index].availableStock;
    } else {
        cart[index].quantity = qty;
    }
    updateCartDisplay();
}

function removeFromCart(index) {
    cart.splice(index, 1);
    updateCartDisplay();
}

function clearCart() {
    if (cart.length === 0) return;
    if (confirm('Clear all items from cart?')) {
        cart = [];
        updateCartDisplay();
    }
}

// ============================================================================
// TOTALS CALCULATION
// ============================================================================
function updateTotals() {
    let subtotal = cart.reduce((sum, item) =>
        sum + (item.unitPrice * item.quantity) - item.discount, 0);

    const taxRate = 0.05;
    const tax = subtotal * taxRate;
    const discount = parseFloat($('#discount').val()) || 0;
    const total = subtotal + tax - discount;

    $('#subtotal').text('$' + subtotal.toFixed(2));
    $('#tax').text('$' + tax.toFixed(2));
    $('#total').text('$' + total.toFixed(2));
}

// ============================================================================
// CLIENT SEARCH
// ============================================================================
let clientSearchTimeout;
$('#searchClient').on('input', function () {
    const term = $(this).val().trim();
    if (term.length < 2) {
        $('#clientSearchResults').empty();
        return;
    }

    clearTimeout(clientSearchTimeout);
    clientSearchTimeout = setTimeout(() => searchClientsAPI(term), 300);
});

function searchClientsAPI(term) {
    url =  baseUrl + 'api/Api/SearchClients',
    console.log(url);
    $.ajax({
        url: url,
        data: { term },
        success: function (clients) {
            if (clients.length === 0) {
                $('#clientSearchResults').html('<p class="text-muted">No clients found</p>');
                return;
            }

            let html = '<div class="list-group">';
            clients.forEach(client => {
                html += `
                    <button class="list-group-item list-group-item-action" 
                            onclick="selectClient(${client.id}, '${escapeHtml(client.fullName)}')">
                        <strong>${client.fullName}</strong><br>
                        <small>${client.phone} ${client.email ? '| ' + client.email : ''}</small>
                    </button>
                `;
            });
            html += '</div>';
            $('#clientSearchResults').html(html);
        }
    });
}

function selectClient(id, name) {
    $('#clientSelect').val(id);
    $('#clientSearchModal').modal('hide');
}

// ============================================================================
// CHECKOUT & SUBMIT
// ============================================================================
function checkout() {
    // Final validation
    if (!selectedLocationId) {
        alert('Please select a location!');
        goToStep(1);
        return;
    }

    if (cart.length === 0) {
        alert('Cart is empty!');
        return;
    }

    const paymentMethod = $('input[name="paymentMethodRadio"]:checked').val();
    const isLoan = paymentMethod === 'Loan';

    if (isLoan && !$('#clientSelect').val()) {
        alert('Loan payment requires a registered client!');
        return;
    }

    if ($('#hasPrescription').is(':checked')) {
        if (!$('#doctorName').val() || !$('#doctorLicense').val()) {
            alert('Please complete prescription information!');
            return;
        }
    }

    // Show loading
    $('#checkoutBtn').prop('disabled', true).html('<i class="bi bi-hourglass-split"></i> Processing...');
    $('#loadingSpinner').css('display', 'flex');

    // Submit sale
    submitSale(isLoan);
}

function submitSale(isLoan) {
    const form = document.createElement('form');
    form.method = 'POST';
    form.action = isLoan ? '/Sales/CreateWithLoan' : '/Sales/Create';
    form.enctype = 'multipart/form-data';

    // CSRF Token
    const token = $('input[name="__RequestVerificationToken"]').val();
    if (!token) {
        // Create token field if not exists
        const tokenField = document.createElement('input');
        tokenField.type = 'hidden';
        tokenField.name = '__RequestVerificationToken';
        tokenField.value = $('meta[name="csrf-token"]').attr('content') || '';
        form.appendChild(tokenField);
    } else {
        addFormField(form, '__RequestVerificationToken', token);
    }

    // Sale data
    const paymentMethod = $('input[name="paymentMethodRadio"]:checked').val();
    addFormField(form, 'Sale.LocationId', selectedLocationId);
    addFormField(form, 'Sale.ClientId', $('#clientSelect').val() || '');
    addFormField(form, 'Sale.PaymentMethod', paymentMethod === 'Loan' ? 'Credit' : paymentMethod);
    addFormField(form, 'Sale.PaymentReference', $('#paymentReference').val());
    addFormField(form, 'Sale.DiscountAmount', $('#discount').val() || 0);
    addFormField(form, 'Sale.TaxAmount', $('#tax').text().replace('$', ''));
    addFormField(form, 'Sale.SubTotal', $('#subtotal').text().replace('$', ''));
    addFormField(form, 'Sale.TotalAmount', $('#total').text().replace('$', ''));
    addFormField(form, 'Sale.Notes', $('#saleNotes').val());
    addFormField(form, 'Sale.HasPrescription', $('#hasPrescription').is(':checked'));
    addFormField(form, 'Sale.PrescriptionText', $('#prescriptionNotes').val());
    addFormField(form, 'Sale.DoctorName', $('#doctorName').val());
    addFormField(form, 'Sale.DoctorLicense', $('#doctorLicense').val());

    // Loan data
    if (isLoan) {
        addFormField(form, 'isLoan', 'true');
        addFormField(form, 'dueDate', $('#dueDate').val());
        addFormField(form, 'numberOfInstallments', $('#numberOfInstallments').val());
        addFormField(form, 'interestRate', $('#interestRate').val());
    }

    // Prescription file
    const prescFile = $('#prescriptionImage')[0]?.files[0];
    if (prescFile) {
        const dt = new DataTransfer();
        dt.items.add(prescFile);
        const fileInput = document.createElement('input');
        fileInput.type = 'file';
        fileInput.name = 'PrescriptionImage';
        fileInput.files = dt.files;
        form.appendChild(fileInput);
    }

    // Cart items
    cart.forEach((item, i) => {
        addFormField(form, `Items[${i}].ProductId`, item.productId);
        addFormField(form, `Items[${i}].ProductName`, item.productName);
        addFormField(form, `Items[${i}].Quantity`, item.quantity);
        addFormField(form, `Items[${i}].UnitPrice`, item.unitPrice);
        addFormField(form, `Items[${i}].Discount`, item.discount);
        addFormField(form, `Items[${i}].TotalPrice`, (item.unitPrice * item.quantity) - item.discount);
    });

    document.body.appendChild(form);
    form.submit();
}

function addFormField(form, name, value) {
    const input = document.createElement('input');
    input.type = 'hidden';
    input.name = name;
    input.value = value ?? '';
    form.appendChild(input);
}

// ============================================================================
// UTILITIES
// ============================================================================
function escapeHtml(text) {
    const map = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#039;' };
    return text ? text.replace(/[&<>"']/g, m => map[m]) : '';
}

// ============================================================================
// KEYBOARD SHORTCUTS
// ============================================================================
$(document).keydown(function (e) {
    // F2 - Focus product search
    if (e.key === 'F2') {
        e.preventDefault();
        if (currentStep === 2) $('#searchProduct').focus();
    }

    // F12 - Checkout
    if (e.key === 'F12') {
        e.preventDefault();
        if (currentStep === 3 && cart.length > 0) checkout();
    }

    // ESC - Clear search / Go back
    if (e.key === 'Escape') {
        $('#searchProduct, #searchClient').val('');
        $('#searchResults, #clientSearchResults').hide();
    }
});