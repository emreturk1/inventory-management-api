param(
    [string]$BaseUrl = "https://localhost:7214",
    [string]$AdminEmail = "admin@inventory.example"
)

$ErrorActionPreference = "Stop"

Write-Host "Inventory Management API - Demo Data Seeder" -ForegroundColor Cyan

# Authenticate as administrator
$securePassword = Read-Host "Enter admin password" -AsSecureString

$password = [System.Net.NetworkCredential]::new(
    "", $securePassword
).Password

$loginBody = @{
    email = $AdminEmail
    password = $password
} | ConvertTo-Json

try {
    $login = Invoke-RestMethod `
        -Uri "$BaseUrl/api/auth/login" `
        -Method Post `
        -ContentType "application/json" `
        -Body $loginBody

    $headers = @{
        Authorization = "Bearer $($login.accessToken)"
    }
}
finally {
    Remove-Variable password, securePassword, loginBody
}

Write-Host "Authentication successful." -ForegroundColor Green

# Demo categories
$categories = @(
    @{
        Name = "Electronics"
        Description = "Electronic devices and computer equipment"
    }
    @{
        Name = "Office Supplies"
        Description = "Office and workplace supplies"
    }
    @{
        Name = "Accessories"
        Description = "Computer and everyday accessories"
    }
)

$categoryIds = @{}

$existingCategories = Invoke-RestMethod `
    -Uri "$BaseUrl/api/categories" `
    -Headers $headers

foreach ($category in $categories) {

    $existing = $existingCategories |
        Where-Object { $_.name -eq $category.Name }

    if ($existing) {
        $categoryIds[$category.Name] = $existing.id

        Write-Host "Category exists: $($category.Name)" `
            -ForegroundColor Yellow

        continue
    }

    $body = @{
        name = $category.Name
        description = $category.Description
    } | ConvertTo-Json

    $created = Invoke-RestMethod `
        -Uri "$BaseUrl/api/categories" `
        -Method Post `
        -Headers $headers `
        -ContentType "application/json" `
        -Body $body

    $categoryIds[$category.Name] = $created.id

    Write-Host "Category created: $($category.Name)" `
        -ForegroundColor Green
}

# Demo products
$products = @(
    @{
        Name = "Mechanical Keyboard"
        SKU = "DEMO-KB-001"
        Description = "RGB mechanical keyboard"
        Price = 6999
        Stock = 45
        Minimum = 10
        Active = $true
        Category = "Electronics"
    }
    @{
        Name = "27-inch Monitor"
        SKU = "DEMO-MN-001"
        Description = "Full HD IPS computer monitor"
        Price = 14999
        Stock = 20
        Minimum = 5
        Active = $true
        Category = "Electronics"
    }
    @{
        Name = "Notebook"
        SKU = "DEMO-NB-001"
        Description = "Premium A5 lined notebook"
        Price = 499
        Stock = 120
        Minimum = 20
        Active = $true
        Category = "Office Supplies"
    }
    @{
        Name = "Desk Organizer"
        SKU = "DEMO-DO-001"
        Description = "Multi-compartment desktop organizer"
        Price = 2499
        Stock = 3
        Minimum = 5
        Active = $true
        Category = "Office Supplies"
    }
    @{
        Name = "USB-C Cable"
        SKU = "DEMO-UC-001"
        Description = "High-speed USB-C charging cable"
        Price = 1999
        Stock = 2
        Minimum = 5
        Active = $true
        Category = "Accessories"
    }
    @{
        Name = "Laptop Sleeve"
        SKU = "DEMO-LS-001"
        Description = "Protective 15-inch laptop sleeve"
        Price = 3999
        Stock = 0
        Minimum = 5
        Active = $false
        Category = "Accessories"
    }
)

$createdCount = 0
$skippedCount = 0

foreach ($product in $products) {

    $result = Invoke-RestMethod `
        -Uri "$BaseUrl/api/products?search=$($product.SKU)&pageSize=100" `
        -Headers $headers

    $existing = $result.items |
        Where-Object { $_.sku -eq $product.SKU }

    if ($existing) {

        Write-Host "Product exists: $($product.Name)" `
            -ForegroundColor Yellow

        if ($existing.stockQuantity -ne $product.Stock) {
            Write-Warning "Existing stock differs from demo stock. No changes made."
        }

        $skippedCount++
        continue
    }

    $body = @{
        name = $product.Name
        sku = $product.SKU
        description = $product.Description
        unitPriceInCents = $product.Price
        minimumStockLevel = $product.Minimum
        isActive = $product.Active
        categoryId = $categoryIds[$product.Category]
    } | ConvertTo-Json

    $created = Invoke-RestMethod `
        -Uri "$BaseUrl/api/products" `
        -Method Post `
        -Headers $headers `
        -ContentType "application/json" `
        -Body $body

    Write-Host "Product created: $($product.Name)" `
        -ForegroundColor Green

    if ($product.Stock -gt 0) {

        $stockBody = @{
            productId = $created.id
            quantity = $product.Stock
            note = "Initial demo warehouse delivery"
        } | ConvertTo-Json

        $movement = Invoke-RestMethod `
            -Uri "$BaseUrl/api/stock/in" `
            -Method Post `
            -Headers $headers `
            -ContentType "application/json" `
            -Body $stockBody

        Write-Host "Stock added: $($movement.newStock)" `
            -ForegroundColor Cyan
    }

    $createdCount++
}

Write-Host ""
Write-Host "Demo data seeding completed." -ForegroundColor Green
Write-Host "Products created: $createdCount"
Write-Host "Products skipped: $skippedCount"