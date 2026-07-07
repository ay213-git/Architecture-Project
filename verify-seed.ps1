param(
    [string]$GatewayBase = "http://localhost:5000"
)

function Invoke-Http {
    param(
        [string]$Method,
        [string]$Url,
        [hashtable]$Headers = @{},
        [string]$Body = $null
    )

    try {
        $params = @{ Method = $Method; Uri = $Url; Headers = $Headers; ErrorAction = 'Stop' }
        if ($Body) { $params.Body = $Body }
        $response = Invoke-WebRequest @params
        return [pscustomobject]@{
            Success = $true
            StatusCode = [int]$response.StatusCode
            Body = $response.Content
        }
    }
    catch {
        $statusCode = $null
        if ($_.Exception.Response -ne $null) {
            $statusCode = [int]$_.Exception.Response.StatusCode
        }

        return [pscustomobject]@{
            Success = $false
            StatusCode = $statusCode
            Body = $_.Exception.Message
        }
    }
}

function Invoke-SqlQuery {
    param(
        [string]$Container,
        [string]$DbName,
        [string]$Query
    )

    $cmd = @(
        "docker", "compose", "-f", "docker-compose.microservices.yml", "exec", "-T", $Container,
        "/opt/mssql-tools18/bin/sqlcmd",
        "-S", "localhost",
        "-U", "sa",
        "-P", "YourStrong@Password123",
        "-C",
        "-Q", "SET NOCOUNT ON; USE $DbName; $Query"
    )

    $output = & $cmd[0] $cmd[1] $cmd[2] $cmd[3] $cmd[4] $cmd[5] $cmd[6] $cmd[7] $cmd[8] $cmd[9] $cmd[10] $cmd[11] $cmd[12] $cmd[13] $cmd[14] $cmd[15] 2>&1
    return ($output | Out-String).Trim()
}

function Invoke-MongoQuery {
    param(
        [string]$Query
    )

    $cmd = @(
        "docker", "compose", "-f", "docker-compose.microservices.yml", "exec", "-T", "mongo",
        "mongosh", "--quiet", "--eval", $Query
    )

    $output = & $cmd[0] $cmd[1] $cmd[2] $cmd[3] $cmd[4] $cmd[5] $cmd[6] $cmd[7] $cmd[8] 2>&1
    return ($output | Out-String).Trim()
}

Write-Host "== Verifying seed data via DB and gateway ==" -ForegroundColor Cyan

Write-Host "\n[1/4] Checking UserAuthService / IdentityService (SQL Server)" -ForegroundColor Yellow
$userAuthSql = Invoke-SqlQuery -Container "userauth-db" -DbName "UserAuthDb" -Query "SELECT COUNT(*) AS UserCount FROM dbo.Users;"
Write-Host $userAuthSql

$identitySql = Invoke-SqlQuery -Container "identity-db" -DbName "IdentityDb" -Query "SELECT COUNT(*) AS UserCount FROM dbo.Users;"
Write-Host $identitySql

Write-Host "\n[2/4] Checking OrderService (SQL Server)" -ForegroundColor Yellow
$orderSql = Invoke-SqlQuery -Container "order-db" -DbName "OrderDb" -Query "SELECT COUNT(*) AS OrderCount FROM dbo.Orders;"
Write-Host $orderSql

Write-Host "\n[3/4] Checking ProductCatalogService (MongoDB)" -ForegroundColor Yellow
$mongoResult = Invoke-MongoQuery -Query "use ProductCatalogDb; db.Products.countDocuments(); db.Products.find().limit(3).toArray();"
Write-Host $mongoResult

Write-Host "\n[4/4] Checking gateway routes" -ForegroundColor Yellow
$catalogResp = Invoke-Http -Method Get -Url "$GatewayBase/api/catalog"
if ($catalogResp.Success -and $catalogResp.StatusCode -eq 200) {
    Write-Host "Catalog gateway: OK ($($catalogResp.StatusCode))"
} else {
    Write-Host "Catalog gateway: FAILED ($($catalogResp.StatusCode)) - $($catalogResp.Body)"
}

$usersResp = Invoke-Http -Method Post -Url "$GatewayBase/api/users" -Headers @{ "Content-Type" = "application/json" } -Body '{"firstName":"Manager","lastName":"User","email":"manager@example.com","password":"Manager123!","phone":"0501234567","address":"Manager Road 1","role":1}'
if ($usersResp.Success) {
    Write-Host "User registration gateway: OK ($($usersResp.StatusCode))"
} else {
    Write-Host "User registration gateway: FAILED ($($usersResp.StatusCode)) - $($usersResp.Body)"
}

$orderResp = Invoke-Http -Method Get -Url "$GatewayBase/api/orders"
if ($orderResp.Success -and $orderResp.StatusCode -eq 200) {
    Write-Host "Orders gateway: OK ($($orderResp.StatusCode))"
} else {
    Write-Host "Orders gateway: FAILED ($($orderResp.StatusCode)) - $($orderResp.Body)"
}

Write-Host "\nDone. Any zero-count DB result or any 404/405/500 gateway result means the seed likely did not land correctly." -ForegroundColor Green
