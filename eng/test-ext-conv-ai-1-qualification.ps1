#Requires -Version 7.5
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ext-conv-ai-1-qualification.ps1')

$count = 0
function Confirm([bool]$Condition, [string]$Case) {
    if (-not $Condition) { throw "Local qualification assertion failed: $Case" }
    $script:count++
}

$gateway = [Uri]'https://gateway.invalid/'
$receiver = [Uri]'https://lookup.invalid/v1.0/invoke/receiver/method/'
Confirm (Test-OqReceiverBase $receiver $gateway 'receiver') 'separate invocation'
Confirm (-not (Test-OqReceiverBase ([Uri]::new($gateway, $receiver.AbsolutePath)) $gateway 'receiver')) 'same origin'
Confirm (-not (Test-OqReceiverBase $receiver $gateway 'wrong-receiver')) 'wrong receiver application'

foreach ($metadata in @(
    @{ isStale = $true },
    @{ isDegraded = $true },
    @{ paging = @{ hasMore = $true } },
    @{ paging = @{ nextCursor = 'more' } },
    @{ isStale = 'false' }
)) {
    $rejected = $false
    try { $null = Read-OqPayload @{ success = $true; payload = @{ outcome = 0 }; metadata = $metadata } }
    catch { $rejected = $_.Exception.Message -ceq 'OQ_QUERY_UNAVAILABLE' }
    Confirm $rejected 'stale, incomplete, or malformed gateway metadata'
}
$value = Read-OqPayload @{ success = $true; payload = @{ outcome = 0 }; metadata = @{ isStale = $false; isDegraded = $false } }
Confirm ($value.outcome -eq 0) 'complete gateway result'

$signal = @{ conversationDeletionSignalId = 'signal-one'; sourceRevision = 19 }
$receipt = @{ signalId = 'signal-one'; sourceRevision = 19; protectedDeletionRevision = 2;
    targetVersion = ('a' * 40); evidence = ('oq-conformance-v1:' + ('A' * 64)) }
Confirm (Test-OqExactReceipt $receipt $signal ('a' * 40)) 'exact receipt'
Confirm (-not (Test-OqExactReceipt $receipt $signal ('b' * 40))) 'foreign target'
$receipt.sourceRevision = 18
Confirm (-not (Test-OqExactReceipt $receipt $signal ('a' * 40))) 'wrong source revision'
$receipt.sourceRevision = 19
$receipt.protectedDeletionRevision = 0
Confirm (-not (Test-OqExactReceipt $receipt $signal ('a' * 40))) 'no persisted receipt'
$receipt.protectedDeletionRevision = 2
$receipt.evidence = 'anything'
Confirm (-not (Test-OqExactReceipt $receipt $signal ('a' * 40))) 'invalid evidence reference'

$source = @{ tenantId = 'tenant-one'; conversationId = 'conversation-one' }
Confirm (Test-OqSameSource $source $source) 'same persisted source'
Confirm (-not (Test-OqSameSource $source @{ tenantId = 'tenant-two'; conversationId = 'conversation-one' })) 'foreign source'
$signal.tenantId = 'tenant-one'
$checkpoint = @{ tenantId = 'tenant-one'; namespaceInstallationId = 'namespace-one'; signalId = 'signal-one';
    sourceRevision = 19; acknowledgedPrefix = 2; publicationOffset = 3; lastOffset = 4 }
Confirm (Test-OqRetainedPoisonPrefix $checkpoint $checkpoint $signal 'namespace-one') 'poison blocks the later indexed entry'
$changed = $checkpoint.Clone()
$changed.acknowledgedPrefix = 4
Confirm (-not (Test-OqRetainedPoisonPrefix $checkpoint $changed $signal 'namespace-one')) 'poison was skipped'
$changed = $checkpoint.Clone()
$changed.lastOffset = 3
Confirm (-not (Test-OqRetainedPoisonPrefix $checkpoint $changed $signal 'namespace-one')) 'no later entry to prove ordered blocking'
$changed = $checkpoint.Clone()
$changed.namespaceInstallationId = 'namespace-two'
Confirm (-not (Test-OqRetainedPoisonPrefix $checkpoint $changed $signal 'namespace-one')) 'foreign checkpoint'
Write-Output "Passed $count Local qualification helper assertions. No Live operations executed."
