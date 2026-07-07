param(
    [string]$GatewayBase = "http://localhost:5000",
    [int]$UsersToCreate = 20,
    [int]$DonorsToCreate = 15,
    [int]$GiftsPerDonor = 8,
    [int]$PurchasesToCreate = 120
)

function Invoke-Api {
    param(
        [string]$Method,
        [string]$Url,
        $Body = $null,
        [string]$Token = $null
    )

    $headers = @{ "Content-Type" = "application/json" }
    if ($Token) {
        $headers["Authorization"] = "Bearer $Token"
    }

    $jsonBody = $null
    if ($Body -ne $null) {
        $jsonBody = $Body | ConvertTo-Json -Depth 10
    }

    try {
        $response = Invoke-RestMethod -Uri $Url -Method $Method -Headers $headers -Body $jsonBody -ErrorAction Stop
        return @{ Success = $true; Response = $response }
    }
    catch {
        $status = $null
        $body = $null
        if ($_.Exception.Response -ne $null) {
            try {
                $status = $_.Exception.Response.StatusCode.Value__
                $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
                $body = $reader.ReadToEnd()
                $reader.Close()
            } catch {}
        }
        return @{ Success = $false; Error = $_.Exception.Message; StatusCode = $status; Body = $body }
    }
}

Write-Host "Gateway base: $GatewayBase"
Write-Host "Creating seed data..."

$managerEmail = "manager@gmail.com"
$managerPassword = "1234"

Write-Host "`n1) Logging in as manager..."
$loginManager = Invoke-Api -Method Post -Url "$GatewayBase/api/auth/login" -Body @{ Email = $managerEmail; Password = $managerPassword }
$managerToken = $null
if ($loginManager.Success) {
    $managerToken = $loginManager.Response.Token
    Write-Host "Manager token acquired."
} else {
    Write-Warning "Manager login failed: $($loginManager.Body ?? $loginManager.Error)"
    Write-Warning "Skipping manager-only operations (donors and gifts)."
}

Write-Host "`n2) Creating users..."
$users = @()
for ($i = 1; $i -le $UsersToCreate; $i++) {
    $user = @{ UserName = "user$i"; Email = "user$i@example.com"; Phone = ("05{0:D8}" -f (30000000 + $i)); Password = "Pass$i!234" }
    $result = Invoke-Api -Method Post -Url "$GatewayBase/api/users/register" -Body $user
    if ($result.Success) {
        $users += $user
        Write-Host "  Created user: $($user.Email)"
    } else {
        Write-Warning "  Failed user $($user.Email): $($result.Body ?? $result.Error)"
    }
}

$donors = @()
if ($managerToken) {
    Write-Host "`n3) Creating donors..."
    for ($i = 1; $i -le $DonorsToCreate; $i++) {
        $donor = @{ Name = "Donor $i"; Email = "donor$i@example.com"; Phone = ("05{0:D8}" -f (31000000 + $i)) }
        $result = Invoke-Api -Method Post -Url "$GatewayBase/api/donor" -Body $donor -Token $managerToken
        if ($result.Success) {
            $id = $null
            if ($result.Response -is [System.Collections.IDictionary]) {
                if ($result.Response.id) { $id = $result.Response.id }
                elseif ($result.Response.Id) { $id = $result.Response.Id }
            }
            $donors += @{ Data = $donor; Id = $id }
            Write-Host "  Created donor: $($donor.Name) (id: $id)"
        } else {
            Write-Warning "  Failed donor $($donor.Name): $($result.Body ?? $result.Error)"
        }
    }
} else {
    Write-Warning "No manager token - skipping donor creation."
}

$gifts = @()
if ($managerToken -and $donors.Count -gt 0) {
    Write-Host "`n4) Creating gifts..."
    $categories = @( "Car", "HomeAndFamily", "GiftsForWomen", "GiftsForMen", "TourismAndVacation", "ShoppingForKids", "BeautyAndGrooming", "ElectricalProducts" )
    $rand = [Random]::new()
    foreach ($donor in $donors) {
        if (-not $donor.Id) { continue }
        for ($j = 1; $j -le $GiftsPerDonor; $j++) {
            $gift = @{ Name = "Gift-$($donor.Data.Name)-$j"; Description = "Seeded gift $j for $($donor.Data.Name)"; Category = $categories[$rand.Next(0, $categories.Count)]; Price = [math]::Round((20 + $rand.NextDouble() * 180), 2); DonorId = $donor.Id }
            $result = Invoke-Api -Method Post -Url "$GatewayBase/api/gift" -Body $gift -Token $managerToken
            if ($result.Success) {
                $id = $null
                if ($result.Response -is [System.Collections.IDictionary]) {
                    if ($result.Response.id) { $id = $result.Response.id }
                    elseif ($result.Response.Id) { $id = $result.Response.Id }
                }
                $gifts += @{ Data = $gift; Id = $id }
                Write-Host "  Created gift: $($gift.Name) (id: $id)"
            } else {
                Write-Warning "  Failed gift $($gift.Name): $($result.Body ?? $result.Error)"
            }
        }
    }
} else {
    Write-Warning "Skipping gift creation because no manager token or no donors."
}

if ($users.Count -gt 0 -and $gifts.Count -gt 0) {
    Write-Host "`n5) Creating purchases..."
    $firstUser = $users[0]
    $loginUser = Invoke-Api -Method Post -Url "$GatewayBase/api/auth/login" -Body @{ Email = $firstUser.Email; Password = $firstUser.Password }
    if ($loginUser.Success) {
        $userToken = $loginUser.Response.Token
        $rand = [Random]::new()
        for ($k = 1; $k -le $PurchasesToCreate; $k++) {
            $gift = $gifts[$rand.Next(0, $gifts.Count)]
            $purchase = @{ GiftId = $gift.Id; Quantity = $rand.Next(1, 5) }
            $result = Invoke-Api -Method Post -Url "$GatewayBase/api/purchase" -Body $purchase -Token $userToken
            if ($result.Success) {
                Write-Host "  Created purchase #$k for gift id $($gift.Id) qty $($purchase.Quantity)"
            } else {
                Write-Warning "  Failed purchase #$k: $($result.Body ?? $result.Error)"
            }
        }
    } else {
        Write-Warning "User login failed for purchases: $($loginUser.Body ?? $loginUser.Error)"
    }
} else {
    Write-Warning "Skipping purchases because no users or no gifts."
}

Write-Host "`nSeed complete."
