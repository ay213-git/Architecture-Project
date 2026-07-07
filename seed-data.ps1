param()

function Invoke-Api {
    param(
        [string]$Method,
        [string]$Url,
        $Body = $null,
        [string]$Token = $null
    )

    $headers = @{ }
    if ($Token) {
        $headers["Authorization"] = "Bearer $Token"
    }

    $bodyJson = $null
    if ($Body -ne $null) {
        $bodyJson = $Body | ConvertTo-Json -Depth 10
    }

    try {
        $response = Invoke-RestMethod -Uri $Url -Method $Method -Headers $headers -ContentType "application/json" -Body $bodyJson -ErrorAction Stop
        return @{ Success = $true; Response = $response }
    }
    catch {
        $errorMessage = $_.Exception.Message
        $statusCode = $null
        $responseBody = $null
        if ($_.Exception.Response -ne $null) {
            try { $statusCode = $_.Exception.Response.StatusCode.Value__ } catch { $statusCode = $_.Exception.Response.StatusCode }
            try {
                $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
                $responseBody = $reader.ReadToEnd()
                $reader.Close()
            }
            catch { }
        }
        return @{ Success = $false; Error = $errorMessage; StatusCode = $statusCode; Body = $responseBody }
    }
}

$gatewayBase = "http://localhost:5000"

Write-Host "Seeding data through gateway..."

Write-Host "1) Registering identity user..."
$result = Invoke-Api -Method Post -Url "$gatewayBase/api/auth/register" -Body @{ UserName = "admin"; Email = "admin@example.com"; Password = "Passw0rd!" }
if (-not $result.Success -and $result.StatusCode -ne 409) {
    Write-Host "Identity register failed:" $result.Error
    exit 1
}

Write-Host "2) Logging in identity user..."
$result = Invoke-Api -Method Post -Url "$gatewayBase/api/auth/login" -Body @{ Email = "admin@example.com"; Password = "Passw0rd!" }
if (-not $result.Success) {
    Write-Host "Identity login failed:" $result.Error
    exit 1
}
$identityToken = $result.Response.Token

Write-Host "3) Creating manager user..."
$result = Invoke-Api -Method Post -Url "$gatewayBase/api/users/register" -Body @{ FirstName = "Manager"; LastName = "User"; Email = "manager@example.com"; Password = "Manager123!"; Phone = "0501234567"; Address = "Manager Road 1"; Role = 1 }
if (-not $result.Success -and $result.StatusCode -ne 400) {
    Write-Host "User auth register failed:" $result.Error
    exit 1
}

Write-Host "4) Logging in manager user..."
$result = Invoke-Api -Method Post -Url "$gatewayBase/api/users/login" -Body @{ Email = "manager@example.com"; Password = "Manager123!" }
if (-not $result.Success) {
    Write-Host "User auth login failed:" $result.Error
    exit 1
}
$userToken = $result.Response.Token

Write-Host "5) Creating catalog products..."
$productPayloads = @(
    @{ Name = "Seed Product"; Description = "Sample product from seed script"; Price = 19.99; Stock = 100; Category = "SeedCategory"; Donor = "SeedDonor" },
    @{ Name = "Gift Basket"; Description = "Holiday gift basket"; Price = 49.50; Stock = 25; Category = "Gifts"; Donor = "SeedDonor" },
    @{ Name = "Premium Donation"; Description = "Premium donation item"; Price = 99.99; Stock = 10; Category = "Premium"; Donor = "SeedDonor" }
)
foreach ($payload in $productPayloads) {
    $result = Invoke-Api -Method Post -Url "$gatewayBase/api/catalog" -Body $payload
    if ($result.Success) {
        Write-Host "Created catalog item:" $payload.Name
    } else {
        Write-Host "Catalog create failed for $($payload.Name):" $result.Error
    }
}

Write-Host "6) Creating donor..."
$result = Invoke-Api -Method Post -Url "$gatewayBase/api/donors" -Body @{ Name = "Seed Donor"; Email = "donor@example.com"; Gift = "Seed Gift" } -Token $identityToken
if ($result.Success) {
    Write-Host "Donor created"
} else {
    Write-Host "Donor create failed:" $result.Error
}

Write-Host "7) Creating sample order..."
$catalog = Invoke-Api -Method Get -Url "$gatewayBase/api/catalog"
if ($catalog.Success -and $catalog.Response.Count -gt 0) {
    $firstProduct = $catalog.Response[0]
    $orderPayload = @{ ProductId = $firstProduct.id; Quantity = 2; CustomerName = "Order Customer" }
    $result = Invoke-Api -Method Post -Url "$gatewayBase/api/orders" -Body $orderPayload
    if ($result.Success) {
        Write-Host "Order created"
    } else {
        Write-Host "Order create failed:" $result.Error
    }
} else {
    Write-Host "Could not fetch catalog for order seeding."
}

Write-Host "8) Sending notification..."
$result = Invoke-Api -Method Post -Url "$gatewayBase/api/notifications/email" -Body @{ To = "admin@example.com"; Subject = "Seed script completed"; Body = "Seed data was inserted successfully." } -Token $identityToken
if ($result.Success) {
    Write-Host "Notification sent"
} else {
    Write-Host "Notification failed:" $result.Error
}

Write-Host "Seed script finished."
