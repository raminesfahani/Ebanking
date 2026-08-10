# Seeds accounts/cards and runs sample transfers. With Kafka enabled, ledger posts
# automatically project account balances and statements; payment Posted settles via Ledger.
# Usage: powershell -File ./scripts/demo-transactions.ps1

$ErrorActionPreference = 'Stop'
$base = if ($env:EBANKING_API) { $env:EBANKING_API } else { 'http://localhost:5080' }

function Invoke-Api {
  param([string]$Method, [string]$Path, [object]$Body = $null, [string]$Token = $null)
  $headers = @{ 'Content-Type' = 'application/json' }
  if ($Token) { $headers.Authorization = "Bearer $Token" }
  $params = @{ Method = $Method; Uri = "$base$Path"; Headers = $headers; TimeoutSec = 30 }
  if ($null -ne $Body) { $params.Body = ($Body | ConvertTo-Json -Depth 8 -Compress) }
  return Invoke-RestMethod @params
}

function Decode-JwtSub([string]$jwt) {
  $part = $jwt.Split('.')[1]
  $pad = 4 - ($part.Length % 4)
  if ($pad -lt 4) { $part += '=' * $pad }
  $json = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($part.Replace('-', '+').Replace('_', '/')))
  return ($json | ConvertFrom-Json).sub
}

function Wait-Balance([string]$AccountId, [string]$Token, [decimal]$Min, [int]$Seconds = 30) {
  for ($i = 0; $i -lt $Seconds; $i++) {
    $a = Invoke-Api -Method GET -Path "/accounts/$AccountId" -Token $Token
    if ([decimal]$a.projectedBalance -ge $Min) { return $a }
    Start-Sleep -Seconds 1
  }
  return Invoke-Api -Method GET -Path "/accounts/$AccountId" -Token $Token
}

Write-Host "==> Login"
$login = Invoke-Api -Method POST -Path '/identity/login' -Body @{ email = 'customer@ebank.local'; password = 'Customer123!' }
$token = $login.accessToken
$userId = Decode-JwtSub $token

Write-Host "==> Ensure customer"
$customers = Invoke-Api -Method GET -Path "/customers?userId=$userId" -Token $token
if ($customers -is [System.Array] -and $customers.Count -gt 0) { $customer = $customers[0] }
elseif ($customers -and $customers.id) { $customer = $customers }
else {
  $customer = Invoke-Api -Method POST -Path '/customers' -Token $token -Body @{
    userId = $userId; fullName = 'Demo Customer'; nationalId = 'NID-DEMO-001'
  }
}
$customerId = $customer.id
try { Invoke-Api -Method PUT -Path "/customers/$customerId/kyc" -Token $token -Body @{ status = 1 } | Out-Null } catch {}

Write-Host "==> Open accounts"
$accCurrent = Invoke-Api -Method POST -Path '/accounts' -Token $token -Body @{ customerId = $customerId; type = 0; currency = 'USD'; iban = $null }
$accSavings = Invoke-Api -Method POST -Path '/accounts' -Token $token -Body @{ customerId = $customerId; type = 1; currency = 'USD'; iban = $null }
$accIran = Invoke-Api -Method POST -Path '/accounts' -Token $token -Body @{ customerId = $customerId; type = 0; currency = 'IRR'; iban = $null }

Write-Host "==> Issue cards"
$card1 = Invoke-Api -Method POST -Path '/cards' -Token $token -Body @{ accountId = $accCurrent.id }
$card2 = Invoke-Api -Method POST -Path '/cards' -Token $token -Body @{ accountId = $accSavings.id }

Write-Host "==> Deposit 5000 USD via ledger (Kafka projects balance)"
Invoke-Api -Method POST -Path '/ledger' -Token $token -Body @{
  reference = "DEP-$($accCurrent.id.Substring(0,8))"
  lines = @(
    @{ accountId = 'cash'; side = 0; amount = 5000; currency = 'USD' }
    @{ accountId = $accCurrent.id; side = 1; amount = 5000; currency = 'USD' }
  )
} | Out-Null
$funded = Wait-Balance -AccountId $accCurrent.id -Token $token -Min 5000
Write-Host "    current balance=$($funded.projectedBalance)"

function Complete-Transfer($Source, $Destination, $Amount, $Currency, $Rail, $Label) {
  Write-Host "==> Transfer [$Label] $Amount $Currency rail=$Rail"
  $pay = Invoke-Api -Method POST -Path '/payments' -Token $token -Body @{
    source = $Source; destination = $Destination; amount = $Amount; currency = $Currency; rail = $Rail
  }
  for ($i = 0; $i -lt 4; $i++) {
    Start-Sleep -Milliseconds 800
    try { $pay = Invoke-Api -Method POST -Path "/payments/$($pay.id)/advance" -Token $token } catch { break }
  }
  Write-Host "    payment=$($pay.id) state=$($pay.state)"
  return $pay
}

$p1 = Complete-Transfer $accCurrent.id $accSavings.id 250 'USD' 0 'Internal'
$p2 = Complete-Transfer $accCurrent.id $accSavings.id 180 'USD' 1 'SWIFT'
$p3 = Complete-Transfer $accCurrent.id $accSavings.id 95 'USD' 2 'IranLocal'

Write-Host "==> IRR deposit + transfer"
$accIran2 = Invoke-Api -Method POST -Path '/accounts' -Token $token -Body @{ customerId = $customerId; type = 1; currency = 'IRR'; iban = $null }
Invoke-Api -Method POST -Path '/ledger' -Token $token -Body @{
  reference = 'DEP-IRR'
  lines = @(
    @{ accountId = 'cash-irr'; side = 0; amount = 20000000; currency = 'IRR' }
    @{ accountId = $accIran.id; side = 1; amount = 20000000; currency = 'IRR' }
  )
} | Out-Null
Wait-Balance -AccountId $accIran.id -Token $token -Min 20000000 | Out-Null
$p4 = Complete-Transfer $accIran.id $accIran2.id 1500000 'IRR' 2 'IranLocal-IRR'

Start-Sleep -Seconds 5
Write-Host ""
Write-Host "==== Demo complete (event-driven) ===="
Write-Host "Cards: $($card1.maskedPan) | $($card2.maskedPan)"
Write-Host "Payments: $($p1.id), $($p2.id), $($p3.id), $($p4.id)"
Write-Host "Balances (after Kafka projections/settlement):"
foreach ($id in @($accCurrent.id, $accSavings.id, $accIran.id, $accIran2.id)) {
  $a = Invoke-Api -Method GET -Path "/accounts/$id" -Token $token
  Write-Host ("  {0}  {1}  {2}" -f $a.id.Substring(0,8), $a.currency, $a.projectedBalance)
}
Write-Host "Check /audit and /notifications for Kafka-driven rows."
