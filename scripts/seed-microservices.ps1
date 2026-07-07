<#
Permissions-free microservices seed script.
Seeds only gifts/products, inventory, and purchases/orders.
No manager/user/donor protected endpoints are used.
#>

param(
    [string]$ComposeFile = "docker-compose.microservices.yml",
    [string]$GatewayBase = "http://localhost:5000",
    [int]$TimeoutSeconds = 240,
    [int]$GiftsToCreate = 12,
    [int]$OrdersToCreate = 20
)

function Write-Step {
    param([string]$Message)
    Write-Host "`n== $Message ==" -ForegroundColor Cyan
}

function Wait-ForService {
    param(
        [string]$Url,
        [int]$TimeoutSeconds = 120,
        [bool]$Accept404 = $false
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $resp = Invoke-WebRequest -Uri $Url -TimeoutSec 6 -UseBasicParsing -ErrorAction Stop
            Write-Host "Ready: $Url (HTTP $($resp.StatusCode))"
            return $true
        }
        catch [System.Net.WebException] {
            if ($Accept404 -and $_.Exception.Response) {
                Write-Host "Ready (404 accepted): $Url"
                return $true
            }
        }
        catch {
            # Continue waiting
        }

        Start-Sleep -Seconds 2
    }

    throw "Timed out waiting for $Url"
}

function Invoke-Api {
    param(
        [string]$Method,
        [string]$Url,
        $Body = $null,
        [int]$TimeoutSec = 20
    )

    $headers = @{}
    $jsonBody = $null

    if ($null -ne $Body) {
        $jsonBody = $Body | ConvertTo-Json -Depth 12
        $headers["Content-Type"] = "application/json"
    }

    try {
        $params = @{
            Method = $Method
            Uri = $Url
            ErrorAction = 'Stop'
            TimeoutSec = $TimeoutSec
        }
        if ($headers.Count -gt 0) {
            $params.Headers = $headers
        }
        if ($null -ne $jsonBody) {
            $params.Body = $jsonBody
        }

        $resp = Invoke-RestMethod @params
        return [pscustomobject]@{
            Success = $true
            StatusCode = 200
            Body = $resp
            Error = $null
        }
    }
    catch {
        $statusCode = $null
        $raw = $null

        if ($_.Exception.Response) {
            try {
                $statusCode = [int]$_.Exception.Response.StatusCode
                $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
                $raw = $reader.ReadToEnd()
                $reader.Close()
            }
            catch {
                $raw = $_.Exception.Message
            }
        }

        return [pscustomobject]@{
            Success = $false
            StatusCode = $statusCode
            Body = $null
            Error = $(if ($null -ne $raw -and $raw -ne "") { $raw } else { $_.Exception.Message })
        }
    }
}

$scriptDirectory = $PSScriptRoot
$repoRoot = Split-Path $scriptDirectory -Parent
$composePath = Join-Path $repoRoot $ComposeFile

if (-not (Test-Path $composePath)) {
    throw "Compose file not found: $composePath"
}

Set-Location $repoRoot

Write-Step "Starting Docker compose"
docker compose -f $composePath up -d | Out-Null

Write-Step "Waiting for core endpoints via gateway"
Wait-ForService -Url "$GatewayBase/health" -TimeoutSeconds $TimeoutSeconds
Wait-ForService -Url "$GatewayBase/api/orders" -TimeoutSeconds $TimeoutSeconds
Wait-ForService -Url "$GatewayBase/api/inventory/000000000000000000000000" -TimeoutSeconds $TimeoutSeconds -Accept404 $true

Write-Step "Seeding gifts/products + inventory"
$seededProducts = @()
$categories = @(
    "Car",
    "HomeAndFamily",
    "GiftsForWomen",
    "GiftsForMen",
    "TourismAndVacation",
    "ShoppingForKids",
    "BeautyAndGrooming",
    "ElectricalProducts"
)
$donors = @(
    "Seed Donor A",
    "Seed Donor B",
    "Seed Donor C",
    "Seed Donor D"
)
$rand = [Random]::new()

for ($i = 1; $i -le $GiftsToCreate; $i++) {
    $price = [math]::Round((40 + $rand.NextDouble() * 460), 2)
    $stock = $rand.Next(10, 30)
    $donorName = $donors[$rand.Next(0, $donors.Count)]

    $productBody = @{
        name = "Seed Gift $i"
        description = "Seeded permission-free gift $i"
        price = $price
        stock = $stock
        category = $categories[$rand.Next(0, $categories.Count)]
        donor = $donorName
    }

    $productId = $null
    $createdViaCatalog = $false

    $productRes = Invoke-Api -Method POST -Url "$GatewayBase/api/catalog" -Body $productBody
    if ($productRes.Success -and $productRes.Body.id) {
        $productId = [string]$productRes.Body.id
        $createdViaCatalog = $true
    }
    else {
        # Fallback mode when catalog route is unavailable: keep flow permission-free via inventory + orders.
        $productId = [Guid]::NewGuid().ToString("N").Substring(0, 24)
        Write-Warning "Catalog unavailable for Seed Gift ${i}. Using synthetic ProductId=$productId"
    }

    $stockRes = Invoke-Api -Method POST -Url "$GatewayBase/api/inventory/$productId/stock" -Body $stock
    if (-not $stockRes.Success) {
        Write-Warning "Failed inventory set for ${productId}: $($stockRes.Error)"
        continue
    }

    $seededProducts += [pscustomobject]@{
        Id = $productId
        Name = "Seed Gift $i"
        Price = $price
        Stock = $stock
        Source = $(if ($createdViaCatalog) { "catalog" } else { "synthetic" })
    }

    Write-Host "Created gift/product: Seed Gift $i | ProductId=$productId | Stock=$stock | Source=$($(if ($createdViaCatalog) { "catalog" } else { "synthetic" }))"
}

Write-Step "Seeding purchases/orders"
if ($seededProducts.Count -eq 0) {
    Write-Warning "No products were seeded, skipping orders."
}
else {
    for ($k = 1; $k -le $OrdersToCreate; $k++) {
        $product = $seededProducts[$rand.Next(0, $seededProducts.Count)]
        $maxQty = [Math]::Min(4, [Math]::Max(2, $product.Stock))
        $quantity = $rand.Next(1, $maxQty)
        $totalPrice = [math]::Round(($product.Price * $quantity), 2)

        $orderBody = @{
            userId = $rand.Next(1000, 9999)
            productId = $product.Id
            quantity = $quantity
            totalPrice = $totalPrice
        }

        $orderRes = Invoke-Api -Method POST -Url "$GatewayBase/api/orders" -Body $orderBody
        if ($orderRes.Success) {
            Write-Host "Created purchase/order #$k | ProductId=$($product.Id) | Qty=$quantity"
        }
        else {
            Write-Warning "Failed order #$k for ProductId=$($product.Id): $($orderRes.Error)"
        }
    }
}

Write-Step "Seed summary"
Write-Host "Gifts seeded:      $($seededProducts.Count)"
Write-Host "Orders attempted:  $OrdersToCreate"
Write-Host "`
Done."
Write-Host "Verify quickly:"
Write-Host "  GET $GatewayBase/api/catalog"
Write-Host "  GET $GatewayBase/api/orders"
Write-Host "  GET $GatewayBase/api/inventory/<productId>"
