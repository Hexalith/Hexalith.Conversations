#Requires -Version 7.5
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ArtifactsPath,
    [string]$LiveManifest
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ext-conv-ai-1-qualification.ps1')
if ([string]::IsNullOrWhiteSpace($LiveManifest)) { $LiveManifest = $env:EXT_CONV_AI_1_LIVE_MANIFEST }
$repository = Split-Path -Parent $PSScriptRoot
New-Item -ItemType Directory -Path $ArtifactsPath -Force | Out-Null
$runPath = Join-Path $ArtifactsPath ('live-' + [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffffffZ'))
New-Item -ItemType Directory -Path $runPath | Out-Null
$evidence = [ordered]@{ Mode = 'Live'; Result = 'BLOCKED'; EvidenceKind = 'AuthenticatedPersistedRuntime';
    EvidenceLevel = 4; QualificationScope = 'OQ-5.4-1'; AgentsStory83Gated = $true;
    TargetCommit = $null; ManifestPath = $LiveManifest; Gates = @(); Lanes = @() }

function Save-Evidence {
    $path = Join-Path $runPath 'live-evidence.json'
    $temporary = Join-Path $runPath ([IO.Path]::GetRandomFileName())
    $bytes = [Text.Encoding]::UTF8.GetBytes(($evidence | ConvertTo-Json -Depth 20))
    $file = [IO.File]::Open($temporary, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $file.Write($bytes); $file.Flush($true) } finally { $file.Dispose() }
    [IO.File]::Move($temporary, $path, $true)
}
function Block([string]$code, [string]$reason) {
    $evidence.Gates += @{ Code = $code; Result = 'BLOCKED'; Reason = $reason }
    Save-Evidence
    throw "EXT-CONV-AI-1 Live BLOCKED [$code]: $reason. Evidence: $runPath/live-evidence.json"
}
function Fail([string]$code, [string]$reason) {
    $evidence.Result = 'FAIL'
    $evidence.Gates += @{ Code = $code; Result = 'FAIL'; Reason = $reason }
    Save-Evidence
    throw "EXT-CONV-AI-1 Live FAIL [$code]: $reason. Evidence: $runPath/live-evidence.json"
}
function Require-Text($value, [string]$name) {
    if ($value -isnot [string] -or [string]::IsNullOrWhiteSpace($value) -or $value -eq 'Pending') {
        Block 'RUNTIME_REFERENCE_MISSING' "Missing exact $name."
    }
    return $value
}
function Assert-Live([bool]$condition, [string]$code, [string]$reason) {
    if (-not $condition) { Fail $code $reason }
}
function Payload($response) {
    try { return Read-OqPayload $response.Body -RequireSdk:$response.Receiver }
    catch { Fail 'SOURCE_QUERY_INVALID' "Authenticated query $($response.Name) did not return a complete valid JSON object." }
}
function Assert-Outcome($response, [string]$expected) {
    if ($expected -eq 'Available') {
        Assert-Live ($response.Status -ge 200 -and $response.Status -lt 300) 'LIVE_HTTP_FAILURE' "Operation $($response.Name) did not succeed."
    }
    $value = Payload $response
    $names = @('Available', 'Absent', 'ConversationDeleted', 'PrincipalRemovedFromConversation',
        'Denied', 'Unavailable', 'Conflict', 'Quarantined', 'Invalid')
    $actual = if ($value -is [System.Collections.IDictionary]) { $value.outcome } else { $null }
    if ($actual -is [int] -or $actual -is [long]) {
        $actual = if ($actual -ge 0 -and $actual -lt $names.Count) { $names[[int]$actual] } else { $null }
    }
    Assert-Live ($actual -eq $expected) 'TYPED_OUTCOME_MISMATCH' "Operation $($response.Name) did not return $expected."
    if ($response.Name -in @('c2ReceiverLookup', 'c3ReceiverLookup', 'c4ReceiverLookup')) {
        Assert-Live ($response.Status -eq 200 -and $value.storageIdentity -ceq $manifest.receiverStorageIdentity) 'RECEIVER_STORAGE_MISMATCH' 'Independent receipt lookup did not answer from the exact installed store.'
    }
    return $value
}
function Assert-Admission($response, [string]$requestedMessageId = '') {
    Assert-Live ($response.Status -eq 202) 'COMMAND_NOT_ADMITTED' "Operation $($response.Name) did not return EventStore admission."
    $value = $response.Body
    if ($value -is [System.Collections.IDictionary] -and $value.Contains('correlationId')) {
        Assert-Live ($value['messageId'] -is [string] -and -not [string]::IsNullOrWhiteSpace($value['messageId'])) 'COMMAND_ADMISSION_INVALID' 'The gateway did not identify the admitted command.'
        $result = $value['resultPayload']
        if ($null -eq $result) { return }
        Assert-Live ($result -is [System.Collections.IDictionary]) 'COMMAND_ADMISSION_INVALID' 'The gateway result is not typed.'
        $response.Body = $result
    }
    $result = Assert-Outcome $response 'Available'
    if ($requestedMessageId) {
        Assert-Live ($result['messageId'] -ceq $requestedMessageId) 'COMMAND_MESSAGE_ID_MISMATCH' 'The returned posting identity differs from the requested identity.'
    }
}
function Same-Signal($left, $right) {
    return $null -ne $left -and $null -ne $right -and
        $left.conversationDeletionSignalId -ceq $right.conversationDeletionSignalId -and
        $left.sourceRevision -eq $right.sourceRevision -and $left.sourceStream -ceq $right.sourceStream -and
        $left.tenantId -ceq $right.tenantId -and $left.conversationId -ceq $right.conversationId -and
        $left.approvalReference -ceq $right.approvalReference -and $left.sourceContractVersion -eq $right.sourceContractVersion
}
function Same-Receipt($left, $right) {
    return $null -ne $left -and $null -ne $right -and $left.signalId -ceq $right.signalId -and
        $left.sourceRevision -eq $right.sourceRevision -and
        $left.protectedDeletionRevision -eq $right.protectedDeletionRevision -and
        $left.targetVersion -ceq $right.targetVersion -and $left.evidence -ceq $right.evidence
}

if (-not $LiveManifest -or -not (Test-Path -LiteralPath $LiveManifest -PathType Leaf)) {
    Block 'LIVE_MANIFEST_MISSING' 'An exact installed runtime manifest is required before any Live call.'
}
try {
    $manifestBytes = [IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $LiveManifest).Path)
    $manifest = [Text.UTF8Encoding]::new($false, $true).GetString($manifestBytes) | ConvertFrom-Json -AsHashtable -DateKind String
}
catch { Block 'LIVE_MANIFEST_INVALID' 'The installed runtime manifest is not valid JSON.' }
Assert-Live ($manifest.schemaVersion -eq 1) 'LIVE_MANIFEST_INVALID' 'The runtime manifest schema version must be 1.'
$head = (& git -C $repository rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $head -notmatch '^[0-9a-f]{40}$') { Block 'TARGET_UNAVAILABLE' 'Cannot resolve the immutable source target.' }
$evidence.TargetCommit = $head
$clean = & git -C $repository status --porcelain
if ($LASTEXITCODE -ne 0 -or $clean) { Block 'TARGET_NOT_CLEAN' 'The exact source target has uncommitted changes.' }
$agents = Join-Path (Split-Path -Parent $repository) 'agents'
$registerLines = & git -C $agents show 'HEAD:_bmad-output/planning-artifacts/external-dependency-register.md' 2> $null
if ($LASTEXITCODE -ne 0 -or -not $registerLines) {
    Block 'OWNER_RECORD_UNAVAILABLE' 'The committed Agents owner acceptance record cannot be read.'
}
$register = $registerLines -join "`n"
$recordStart = $register.IndexOf('### EXT-CONV-AI-1 ', [StringComparison]::Ordinal)
$recordEnd = if ($recordStart -ge 0) { $register.IndexOf('### ', $recordStart + 4, [StringComparison]::Ordinal) } else { -1 }
if ($recordStart -lt 0 -or $recordEnd -lt 0) {
    Block 'OWNER_RECORD_UNAVAILABLE' 'The exact accepted Conversations record cannot be isolated.'
}
$record = $register.Substring($recordStart, $recordEnd - $recordStart)
$acceptedTarget = [Regex]::Match($record, '(?m)^\| `TargetVersionOrCommit` \| `([0-9a-f]{40})` \|\s*$')
$acceptedStatus = [Regex]::Match($record, '(?m)^\| `AcceptedStatus` \| `(Committed|Available)` \|\s*$')
if (-not $acceptedTarget.Success -or -not $acceptedStatus.Success -or $acceptedTarget.Groups[1].Value -ne $head) {
    Block 'OWNER_TARGET_NOT_ACCEPTED' 'The committed Agents register has not accepted this exact immutable Conversations target for owner qualification.'
}
Assert-Live ((Require-Text $manifest.targetCommit 'targetCommit') -eq $head) 'TARGET_MISMATCH' 'The installed target differs from the clean source commit.'
foreach ($name in @('tenantId', 'foreignTenantId', 'servicePartyId', 'workerPrincipalId', 'messageId',
    'namespaceInstallationId', 'receiverTargetVersion', 'storageIdentity', 'zeroAgentConversationId',
    'createdFromInclusive', 'createdToExclusive', 'receiverPrincipalId', 'lookupPrincipalId', 'receiverStorageIdentity',
    'rolloverReceiverTargetVersion')) {
    $null = Require-Text $manifest[$name] $name
}
Assert-Live ($manifest.tenantId -ne $manifest.foreignTenantId) 'SCOPE_INVALID' 'Cross-tenant fixture must use a different tenant.'
Assert-Live ($manifest.workerPrincipalId -ne $manifest.servicePartyId) 'WORKER_IDENTITY_INVALID' 'Worker principal and immutable Party must be distinct identities.'
Assert-Live ($manifest.receiverTargetVersion -cmatch '^[0-9a-f]{40}$' -and
    $manifest.rolloverReceiverTargetVersion -cmatch '^[0-9a-f]{40}$' -and
    $manifest.receiverTargetVersion -cne $manifest.rolloverReceiverTargetVersion) 'RECEIVER_TARGET_INVALID' 'Initial and rollover receiver targets must be distinct canonical commits.'
try {
    $from = [DateTimeOffset]::Parse($manifest.createdFromInclusive, [Globalization.CultureInfo]::InvariantCulture)
    $to = [DateTimeOffset]::Parse($manifest.createdToExclusive, [Globalization.CultureInfo]::InvariantCulture)
    if ($manifest.createdFromInclusive -cnotmatch '(Z|\+00:00)$' -or
        $manifest.createdToExclusive -cnotmatch '(Z|\+00:00)$' -or
        $from.Offset -ne [TimeSpan]::Zero -or $to.Offset -ne [TimeSpan]::Zero -or $from -ge $to) { throw 'Invalid UTC window' }
}
catch { Block 'RUNTIME_WINDOW_INVALID' 'The installed count window must be an increasing explicit UTC half-open interval.' }
$bases = $manifest.bases
$credentials = $manifest.credentialReferences
$operations = $manifest.operations
Assert-Live ($bases -is [System.Collections.IDictionary] -and $credentials -is [System.Collections.IDictionary] -and
    $operations -is [System.Collections.IDictionary]) 'LIVE_MANIFEST_INVALID' 'Bases, credential references and operations are required.'
foreach ($name in @('gateway', 'parties', 'receiver', 'control', 'observer')) {
    $raw = Require-Text $bases[$name] "bases.$name"
    $uri = $null
    if (-not [Uri]::TryCreate($raw, [UriKind]::Absolute, [ref]$uri) -or
        ($uri.Scheme -ne 'https' -and -not ($uri.Scheme -eq 'http' -and $uri.IsLoopback)) -or
        $uri.UserInfo -or $uri.Query -or $uri.Fragment) {
        Block 'TARGET_URI_INVALID' "Base $name must use HTTPS or loopback HTTP."
    }
    $bases[$name] = $uri.AbsoluteUri.TrimEnd('/') + '/'
}
Assert-Live (([Uri]$bases.parties).GetLeftPart([UriPartial]::Authority) -ine ([Uri]$bases.gateway).GetLeftPart([UriPartial]::Authority) -and
    (Test-OqReceiverBase ([Uri]$bases.receiver) ([Uri]$bases.gateway) $manifest.receiverPrincipalId)) 'INDEPENDENT_TARGET_MISSING' 'Parties and the exact receiver invocation must use origins independent of the gateway.'
$roles = @('service', 'human', 'approver', 'worker', 'party', 'receiver', 'control', 'observer', 'receiverChannel')
foreach ($name in $roles) {
    $reference = Require-Text $credentials[$name] "credentialReferences.$name"
    try { $null = Get-OqCredential $reference -AllowPublishedAssertion:($name -ceq 'receiver') }
    catch { Block 'CREDENTIAL_UNAVAILABLE' "Credential reference $name is not installed or valid." }
}
Assert-Live (@($roles | ForEach-Object { $credentials[$_] } | Sort-Object -Unique -CaseSensitive).Count -eq $roles.Count -and
    @($roles | ForEach-Object { Get-OqCredential $credentials[$_] -AllowPublishedAssertion:($_ -ceq 'receiver') } |
        Sort-Object -Unique -CaseSensitive).Count -eq $roles.Count) 'ROLE_SEPARATION_MISSING' 'Each role must use a separately installed credential value and reference.'
Assert-Live ($credentials.service -ne $credentials.approver -and $credentials.service -ne $credentials.worker -and
    $credentials.service -ne $credentials.human -and $credentials.service -ne $credentials.party -and
    $credentials.approver -ne $credentials.worker) 'ROLE_SEPARATION_MISSING' 'Service, human, approval, Parties and worker credentials must be distinct.'

$required = @('identity', 'party', 'receiverIdentity', 'c1ParticipantReadBefore', 'c1Membership', 'c1ParticipantReadAfterFirst', 'c1MembershipRetry',
    'c1ParticipantRead', 'c1MembershipConflict', 'c1MissingMessage', 'c1Post', 'c1MessageReadAfterFirst', 'c1PostRetry', 'c1MessageRead',
    'c1RosterRead', 'c1Catalogue', 'c1ZeroAgentSource', 'c1Count', 'c1CurrentRead', 'c1Edit', 'c1EditedRead',
    'c1Delete', 'c1DeletedRead', 'c2Approve', 'c2SourceBefore',
    'c2Dispatch', 'c2SourceAfter', 'c2ReceiverLookup', 'c3Approve', 'c3SourcePending', 'c3ReceiverOutage',
    'c3SourceOutage', 'c3Restart', 'c3SourceRestart', 'c3TargetRollover', 'c3ReceiverIdentity', 'c3CurrentBinding', 'c3Retry', 'c3SourceAcknowledged',
    'c3ReceiverLookup', 'c4CrossTenant', 'c4Revoked', 'c4DeletedRead', 'c4RemovedBefore', 'c4Remove', 'c4RemovedRead',
    'c4PoisonSourceBefore', 'c4NamespaceCheckpointBefore', 'c4PoisonInject',
    'c4PoisonSourceAfter', 'c4NamespaceCheckpointAfter', 'c4ReceiverLookup')
Assert-Live ($operations.Count -eq $required.Count -and @($operations.Keys | Where-Object { $_ -cnotin $required }).Count -eq 0) 'LIVE_OPERATION_SET_INVALID' 'The installed operation set must exactly match this verifier.'
$manifestDirectory = Split-Path -Parent (Resolve-Path -LiteralPath $LiveManifest).Path
# These checks read the committed owner record and locally pinned files; they perform no seam effect.
try { $qualification = Get-OqQualification $register $LiveManifest $manifest $head $manifestBytes }
catch {
    $code = if ($_.Exception.Message -cmatch '^OQ_[A-Z_]+(?::[A-Za-z0-9_-]+)?$') { $_.Exception.Message } else { 'OQ_PREREQUISITE_INVALID' }
    Block $code 'The accepted cohort prerequisites or immutable installed input bindings are unavailable.'
}
foreach ($name in $required) {
    $operation = $operations[$name]
    Assert-Live ($operation -is [System.Collections.IDictionary]) 'LIVE_OPERATION_MISSING' "Operation $name is required."
    $baseName = Require-Text $operation.base "operations.$name.base"
    $credentialName = Require-Text $operation.credential "operations.$name.credential"
    Assert-Live ($baseName -cin @('gateway', 'parties', 'receiver', 'control', 'observer') -and
        $credentialName -cin $roles -and $bases.Contains($baseName) -and $credentials.Contains($credentialName)) 'LIVE_OPERATION_INVALID' "Operation $name has no installed target or credential reference."
    if ($name -cin @('c1Catalogue', 'c1ZeroAgentSource', 'c4NamespaceCheckpointBefore', 'c4NamespaceCheckpointAfter')) {
        Assert-Live ($baseName -ceq 'observer' -and $credentialName -ceq 'observer') 'OBSERVER_TARGET_INVALID' 'Catalogue, zero-use fixture and durable namespace observations require the independently authenticated observer.'
    }
    if ($name -cin @('c2Dispatch', 'c3ReceiverOutage', 'c3Restart', 'c3TargetRollover', 'c3Retry', 'c4PoisonInject')) {
        Assert-Live ($baseName -ceq 'control' -and $credentialName -ceq 'control') 'CONTROL_TARGET_INVALID' 'Qualification effects require the independently authenticated install-scoped control.'
    }
    if ($baseName -eq 'receiver') {
        Assert-Live ($operation.authentication -ceq 'EventStoreWorkload' -and $credentialName -ceq 'receiver' -and
            $operation.sidecarCredential -ceq 'receiverChannel') 'RECEIVER_AUTHENTICATION_INVALID' 'Receiver queries require a separate lookup workload assertion through its authenticated sidecar.'
    }
    if ($name -in @('receiverIdentity', 'c3ReceiverIdentity', 'c2ReceiverLookup', 'c3ReceiverLookup', 'c4ReceiverLookup')) {
        Assert-Live ($baseName -ceq 'receiver' -and $operation.method -ceq 'POST' -and $operation.path -ceq 'query') 'RECEIVER_LOOKUP_TARGET_INVALID' 'Independent conformance identity and receipt lookup must use the separately authenticated SDK query target.'
    }
    Assert-Live ($operation.method -cin @('GET', 'POST') -and $operation.path -is [string] -and
        $operation.path -match '^[A-Za-z0-9/_?&=.%~-]+$' -and -not $operation.path.StartsWith('/')) 'LIVE_OPERATION_INVALID' "Operation $name has an invalid exact HTTP request."
    $operationUri = [Uri]::new([Uri]$bases[$baseName], $operation.path)
    Assert-Live (([Uri]$bases[$baseName]).IsBaseOf($operationUri)) 'LIVE_OPERATION_INVALID' "Operation $name escapes its authenticated base."
    if ($operation.method -eq 'POST') {
        $bodyFile = Require-Text $operation.bodyFile "operations.$name.bodyFile"
        $full = [IO.Path]::GetFullPath((Join-Path $manifestDirectory $bodyFile))
        Assert-Live ($full.StartsWith($manifestDirectory + [IO.Path]::DirectorySeparatorChar, [StringComparison]::Ordinal) -and
            (Test-Path -LiteralPath $full -PathType Leaf)) 'LIVE_BODY_MISSING' "Operation $name requires a contained request body."
        $operation.bodyFile = $full
        $operation.installedBody = $qualification.Bodies[$bodyFile]
    }
}

function Invoke-Live([string]$name) {
    $operation = $operations[$name]
    try { $token = Get-OqCredential $credentials[$operation.credential] -AllowPublishedAssertion:($operation.base -ceq 'receiver') }
    catch { Block 'CREDENTIAL_UNAVAILABLE' "Operation $name has no current installed credential." }
    $uri = [Uri]::new([Uri]$bases[$operation.base], $operation.path)
    $headers = if ($operation.base -ceq 'receiver') {
        @{ 'X-Hexalith-Workload-Assertion' = $token;
            'dapr-api-token' = (Get-OqCredential $credentials.receiverChannel) }
    } else { @{ Authorization = "Bearer $token" } }
    $parameters = @{ Uri = $uri; Method = $operation.method; Headers = $headers; MaximumRedirection = 0;
        TimeoutSec = 30; SkipHttpErrorCheck = $true; ErrorAction = 'Stop' }
    if ($operation.method -eq 'POST') {
        $parameters.ContentType = 'application/json'
        $parameters.Body = $operation.installedBody
    }
    $evidence.Gates += @{ Code = $name; Result = 'PENDING'; Target = $operation.base; StartedAt = [DateTimeOffset]::UtcNow.ToString('O') }
    Save-Evidence
    try { $response = Invoke-WebRequest @parameters }
    catch { Block 'LIVE_TRANSPORT_UNAVAILABLE' "Authenticated operation $name could not reach its installed target." }
    $responseBytes = $response.RawContentStream.ToArray()
    $digest = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($responseBytes))
    $evidence.Gates += @{ Code = $name; Result = 'OBSERVED'; Status = [int]$response.StatusCode;
        ResponseSha256 = $digest; Target = $operation.base }
    Save-Evidence
    $body = $null
    if ($responseBytes.Length -gt 0) {
        try { $body = [Text.UTF8Encoding]::new($false, $true).GetString($responseBytes) | ConvertFrom-Json -AsHashtable -DateKind String }
        catch {
            if ($name -cne 'c3ReceiverOutage' -or $response.StatusCode -lt 500) {
                Fail 'LIVE_RESPONSE_INVALID' "Operation $name returned invalid JSON."
            }
        }
    }
    return @{ Name = $name; Status = [int]$response.StatusCode; Body = $body; Receiver = ($operation.base -ceq 'receiver') }
}
function Require-Success($response) {
    Assert-Live ($response.Status -ge 200 -and $response.Status -lt 300) 'LIVE_HTTP_FAILURE' "Operation $($response.Name) did not succeed."
    return (Payload $response)
}
function Record-Lane([string]$name, $facts) {
    $evidence.Lanes += @{ Name = $name; Result = 'PASS'; Facts = $facts }
    Save-Evidence
}

function Assert-ConformanceIdentity($identity, [string]$target) {
    Assert-Live ($identity.schemaVersion -eq 1 -and $identity.receiverKind -ceq 'ContractConformance' -and
        $identity.qualificationScope -ceq 'OQ-5.4-1' -and $identity.evidenceLevel -eq 4 -and
        $identity.agentsRuntimeEnabled -is [bool] -and -not $identity.agentsRuntimeEnabled -and
        $identity.tenantId -ceq $manifest.tenantId -and $identity.targetVersion -ceq $target -and
        $identity.storageIdentity -ceq $manifest.receiverStorageIdentity -and
        $identity.receiverPrincipalId -ceq $manifest.receiverPrincipalId -and
        $identity.lookupPrincipalId -ceq $manifest.lookupPrincipalId) 'RECEIVER_SCOPE_MISMATCH' 'The independently authenticated target is not the installed OQ-5.4-1 Level 4 conformance receiver.'
}

try { $evidence.AttemptJournal = Reserve-OqAttempt $qualification (Join-Path $runPath 'live-evidence.json') }
catch { Block 'OQ_ATTEMPT_NOT_RESERVED' 'This accepted target set already has a retained attempt, or its exclusive journal cannot be created.' }
$evidence.TargetSetSha256 = $qualification.Fingerprint
Save-Evidence

try {
$identity = Require-Success (Invoke-Live 'identity')
Assert-Live ($identity.commit -eq $head -and $identity.tenantId -eq $manifest.tenantId -and
    $identity.namespaceInstallationId -eq $manifest.namespaceInstallationId -and
    $identity.receiverTargetVersion -eq $manifest.receiverTargetVersion -and
    $identity.storageIdentity -eq $manifest.storageIdentity -and -not [string]::IsNullOrWhiteSpace($identity.authorityRevision)) 'INSTALLED_TARGET_MISMATCH' 'Authenticated runtime identity did not match the exact clean target and installed source, authority, receiver and storage.'
$party = Require-Success (Invoke-Live 'party')
Assert-Live ($party.tenantId -eq $manifest.tenantId -and $party.partyId -eq $manifest.servicePartyId -and
    $party.partyType -eq 'Organization' -and $party.active -eq $true -and
    -not [string]::IsNullOrWhiteSpace($party.identityRevision)) 'PARTY_IDENTITY_UNVERIFIED' 'Independent Parties identity-by-id did not prove the active Branch B Organization Party.'
$receiverIdentity = Require-Success (Invoke-Live 'receiverIdentity')
Assert-ConformanceIdentity $receiverIdentity $manifest.receiverTargetVersion

    $memberBefore = Assert-Outcome (Invoke-Live 'c1ParticipantReadBefore') 'Absent'
    $null = Assert-Outcome (Invoke-Live 'c1Membership') 'Available'
    $memberFirst = Assert-Outcome (Invoke-Live 'c1ParticipantReadAfterFirst') 'Available'
    $null = Assert-Outcome (Invoke-Live 'c1MembershipRetry') 'Available'
    $participant = Assert-Outcome (Invoke-Live 'c1ParticipantRead') 'Available'
    $null = Assert-Outcome (Invoke-Live 'c1MembershipConflict') 'Conflict'
    $missing = Assert-Outcome (Invoke-Live 'c1MissingMessage') 'Absent'
    Assert-Admission (Invoke-Live 'c1Post') $manifest.messageId
    $messageFirst = Assert-Outcome (Invoke-Live 'c1MessageReadAfterFirst') 'Available'
    Assert-Admission (Invoke-Live 'c1PostRetry') $manifest.messageId
    $message = Assert-Outcome (Invoke-Live 'c1MessageRead') 'Available'
    $roster = Assert-Outcome (Invoke-Live 'c1RosterRead') 'Available'
    $catalogue = Require-Success (Invoke-Live 'c1Catalogue')
    $zeroSource = Require-Success (Invoke-Live 'c1ZeroAgentSource')
    $count = Assert-Outcome (Invoke-Live 'c1Count') 'Available'
    $current = Assert-Outcome (Invoke-Live 'c1CurrentRead') 'Available'
    Assert-Admission (Invoke-Live 'c1Edit')
    $edited = Assert-Outcome (Invoke-Live 'c1EditedRead') 'Available'
    Assert-Admission (Invoke-Live 'c1Delete')
    $deleted = Assert-Outcome (Invoke-Live 'c1DeletedRead') 'Available'
    $countFrom = [DateTimeOffset]::MinValue
    $countTo = [DateTimeOffset]::MinValue
    $countWindowMatches = $count.createdFromInclusive -is [string] -and $count.createdToExclusive -is [string] -and
        [DateTimeOffset]::TryParse($count.createdFromInclusive, [Globalization.CultureInfo]::InvariantCulture,
            [Globalization.DateTimeStyles]::None, [ref]$countFrom) -and
        [DateTimeOffset]::TryParse($count.createdToExclusive, [Globalization.CultureInfo]::InvariantCulture,
            [Globalization.DateTimeStyles]::None, [ref]$countTo) -and
        $count.createdFromInclusive -cmatch '(Z|\+00:00)$' -and $count.createdToExclusive -cmatch '(Z|\+00:00)$' -and
        $countFrom.Offset -eq [TimeSpan]::Zero -and $countTo.Offset -eq [TimeSpan]::Zero -and
        $countFrom -eq $from -and $countTo -eq $to
    Assert-Live ($from.Offset -eq [TimeSpan]::Zero -and $to.Offset -eq [TimeSpan]::Zero -and $from -lt $to -and
        $catalogue.complete -eq $true -and $catalogue.tenantId -eq $manifest.tenantId -and
        -not [string]::IsNullOrWhiteSpace($catalogue.checkpoint)) 'C1_CATALOGUE_UNAVAILABLE' 'The authenticated complete tenant catalogue and UTC half-open window are required.'
    $eligible = @($catalogue.entries | Where-Object { $_.active -eq $true -and
        [DateTimeOffset]$_.createdAt -ge $from -and [DateTimeOffset]$_.createdAt -lt $to })
    $zero = @($eligible | Where-Object { $_.conversationId -eq $manifest.zeroAgentConversationId })
    $aiMembers = @($roster.participants | Where-Object { $_.participantPartyId -ceq $manifest.servicePartyId })
    Assert-Live ($participant.tenantId -ceq $manifest.tenantId -and
        (Test-OqSameSource $memberBefore $participant) -and $memberBefore.sourceRevision -gt 0 -and
        $participant.sourceRevision -gt $memberBefore.sourceRevision -and $memberBefore.agentParticipantPresent -eq $false -and
        $participant.agentParticipantPresent -eq $true -and $memberFirst.agentParticipantPresent -eq $true -and
        $null -eq $participant.participants -and $null -eq $participant.messages -and [long]$participant.sourceRevision -gt 0 -and
        (Test-OqSameSource $memberFirst $participant) -and $memberFirst.sourceRevision -eq $participant.sourceRevision -and
        (Test-OqSameSource $participant $roster) -and $aiMembers.Count -eq 1 -and
        $aiMembers[0].participantType -ceq 'AIAgent' -and $aiMembers[0].participantRole -ceq 'Member' -and
        (Test-OqSameSource $participant $missing) -and $missing.sourceRevision -eq $participant.sourceRevision -and
        $missing.agentParticipantPresent -eq $true -and $null -eq $missing.messages -and
        (Test-OqSameSource $participant $message) -and (Test-OqSameSource $messageFirst $message) -and
        $message.sourceRevision -gt $participant.sourceRevision -and $messageFirst.sourceRevision -eq $message.sourceRevision -and
        $message.messages.Count -eq 1 -and $message.messages[0].messageId -eq $manifest.messageId -and
        $message.messages[0].authorPartyId -ceq $manifest.servicePartyId -and
        $message.messages[0].provenance.aiGenerated -eq $true -and
        -not [string]::IsNullOrWhiteSpace($message.messages[0].text) -and
        -not [string]::IsNullOrWhiteSpace($message.messages[0].provenance.agentCallTraceReference) -and
        @($roster.participants | Where-Object { $_.participantRole -eq 'Facilitator' }).Count -gt 0 -and
        (Test-OqSameSource $message $current) -and (Test-OqSameSource $current $edited) -and (Test-OqSameSource $edited $deleted) -and
        $edited.sourceRevision -gt $current.sourceRevision -and $deleted.sourceRevision -gt $edited.sourceRevision -and
        @($current.messages | Where-Object { $_.messageId -eq $manifest.messageId }).Count -eq 1 -and
        $edited.messages.Count -eq 1 -and $edited.messages[0].messageId -eq $manifest.messageId -and
        $edited.messages[0].provenance.humanEdited -eq $true -and
        -not [string]::IsNullOrWhiteSpace($edited.messages[0].provenance.editedByPartyId) -and
        $edited.messages[0].provenance.aiGenerated -eq $true -and
        $edited.messages[0].provenance.agentCallTraceReference -ceq $message.messages[0].provenance.agentCallTraceReference -and
        -not [string]::IsNullOrWhiteSpace($edited.messages[0].text) -and $edited.messages[0].text -cne $message.messages[0].text -and
        $deleted.messages.Count -eq 1 -and $deleted.messages[0].messageId -eq $manifest.messageId -and
        $deleted.messages[0].deleted -eq $true -and $null -eq $deleted.messages[0].text -and
        $zero.Count -eq 1 -and $zeroSource.conversationId -eq $manifest.zeroAgentConversationId -and
        $zeroSource.tenantId -eq $manifest.tenantId -and $zeroSource.isCreated -eq $true -and
        $zeroSource.isDeleted -eq $false -and $zeroSource.agentCallCount -eq 0 -and
        [long]$zeroSource.sourceRevision -gt 0 -and [long]$count.count -eq $eligible.Count -and
        $countWindowMatches -and
        $count.catalogCheckpoint -eq $catalogue.checkpoint) 'C1_PERSISTENCE_MISMATCH' 'Membership, deterministic posting, current content, facilitator or source count was not independently persisted.'
    Record-Lane 'C1' @{ PriorSourceRevision = $memberBefore.sourceRevision; MemberSourceRevision = $participant.sourceRevision; MessageId = $manifest.messageId; CountCheckpoint = $count.catalogCheckpoint }

    Assert-Admission (Invoke-Live 'c2Approve')
    $before = Assert-Outcome (Invoke-Live 'c2SourceBefore') 'Available'
    $null = Require-Success (Invoke-Live 'c2Dispatch')
    $after = Assert-Outcome (Invoke-Live 'c2SourceAfter') 'Available'
    $remote = Assert-Outcome (Invoke-Live 'c2ReceiverLookup') 'Available'
    Assert-Live ((Same-Signal $before.signal $after.signal) -and $after.signal.sourceRevision -gt 0 -and
        $null -eq $before.acknowledgement -and $before.acknowledgedSourceRevision -eq 0 -and
        $after.signal.tenantId -ceq $manifest.tenantId -and
        $after.acknowledgedSourceRevision -eq $after.signal.sourceRevision -and
        (Same-Receipt $remote.acknowledgement $after.acknowledgement) -and
        (Test-OqExactReceipt $after.acknowledgement $after.signal $manifest.receiverTargetVersion)) 'C2_RECEIPT_MISMATCH' 'Checkpoint or authenticated independent receiver receipt did not bind the exact stable deletion signal.'
    Record-Lane 'C2' @{ SignalId = $after.signal.conversationDeletionSignalId; SourceRevision = $after.signal.sourceRevision; ProtectedDeletionRevision = $after.acknowledgement.protectedDeletionRevision }

    Assert-Admission (Invoke-Live 'c3Approve')
    $pending = Assert-Outcome (Invoke-Live 'c3SourcePending') 'Available'
    $outageCall = Invoke-Live 'c3ReceiverOutage'
    $outage = Assert-Outcome (Invoke-Live 'c3SourceOutage') 'Available'
    $null = Require-Success (Invoke-Live 'c3Restart')
    $restarted = Assert-Outcome (Invoke-Live 'c3SourceRestart') 'Available'
    $null = Require-Success (Invoke-Live 'c3TargetRollover')
    Assert-ConformanceIdentity (Require-Success (Invoke-Live 'c3ReceiverIdentity')) $manifest.rolloverReceiverTargetVersion
    $currentBinding = Require-Success (Invoke-Live 'c3CurrentBinding')
    Assert-Live ($currentBinding.commit -ceq $head -and $currentBinding.tenantId -ceq $manifest.tenantId -and
        $currentBinding.namespaceInstallationId -ceq $manifest.namespaceInstallationId -and
        $currentBinding.storageIdentity -ceq $manifest.storageIdentity -and
        $currentBinding.receiverTargetVersion -ceq $manifest.rolloverReceiverTargetVersion -and
        -not [string]::IsNullOrWhiteSpace($currentBinding.authorityRevision)) 'ROLLOVER_BINDING_MISMATCH' 'The current source binding did not select the authenticated conformance successor before retry.'
    $null = Require-Success (Invoke-Live 'c3Retry')
    $retried = Assert-Outcome (Invoke-Live 'c3SourceAcknowledged') 'Available'
    $retryReceipt = Assert-Outcome (Invoke-Live 'c3ReceiverLookup') 'Available'
    Assert-Live ($outageCall.Status -ge 500 -and $pending.signal.tenantId -ceq $manifest.tenantId -and $null -eq $pending.acknowledgement -and
        (Same-Signal $pending.signal $outage.signal) -and (Same-Signal $pending.signal $restarted.signal) -and
        (Same-Signal $pending.signal $retried.signal) -and $outage.acknowledgement -eq $null -and
        $pending.acknowledgedSourceRevision -eq 0 -and $outage.acknowledgedSourceRevision -eq 0 -and
        $restarted.acknowledgement -eq $null -and $restarted.acknowledgedSourceRevision -eq 0 -and
        $outage.deliveryRevision -eq $restarted.deliveryRevision -and -not [string]::IsNullOrWhiteSpace($outage.lastAttemptId) -and
        $outage.lastAttemptId -eq $restarted.lastAttemptId -and
        $outage.targetVersion -ceq $manifest.receiverTargetVersion -and
        $outage.targetVersion -ceq $restarted.targetVersion -and
        $retried.targetVersion -ceq $manifest.rolloverReceiverTargetVersion -and
        $retried.deliveryRevision -gt $restarted.deliveryRevision -and
        $retried.lastAttemptId -cne $restarted.lastAttemptId -and
        $retried.acknowledgement.signalId -eq $pending.signal.conversationDeletionSignalId -and
        $retried.acknowledgedSourceRevision -eq $pending.signal.sourceRevision -and
        (Same-Receipt $retryReceipt.acknowledgement $retried.acknowledgement) -and
        (Test-OqExactReceipt $retried.acknowledgement $pending.signal $manifest.rolloverReceiverTargetVersion)) 'C3_RETRY_MISMATCH' 'Outage, restart, rollover and retry did not retain one source signal through independent acknowledgement.'
    Record-Lane 'C3' @{ SignalId = $pending.signal.conversationDeletionSignalId; SourceRevision = $pending.signal.sourceRevision; TargetVersion = $retried.acknowledgement.targetVersion }

    $foreign = Assert-Outcome (Invoke-Live 'c4CrossTenant') 'Denied'
    $revoked = Assert-Outcome (Invoke-Live 'c4Revoked') 'Denied'
    $deletedRead = Assert-Outcome (Invoke-Live 'c4DeletedRead') 'ConversationDeleted'
    $beforeRemove = Assert-Outcome (Invoke-Live 'c4RemovedBefore') 'Available'
    Assert-Admission (Invoke-Live 'c4Remove')
    $removedRead = Assert-Outcome (Invoke-Live 'c4RemovedRead') 'PrincipalRemovedFromConversation'
    $poisonBefore = Assert-Outcome (Invoke-Live 'c4PoisonSourceBefore') 'Available'
    $namespaceBefore = Require-Success (Invoke-Live 'c4NamespaceCheckpointBefore')
    $poison = Invoke-Live 'c4PoisonInject'
    $poisonAfter = Assert-Outcome (Invoke-Live 'c4PoisonSourceAfter') 'Quarantined'
    $namespaceAfter = Require-Success (Invoke-Live 'c4NamespaceCheckpointAfter')
    $poisonRemote = Assert-Outcome (Invoke-Live 'c4ReceiverLookup') 'Conflict'
    Assert-Live ($null -eq $foreign.messages -and $null -eq $revoked.messages -and
        $null -eq $foreign.participants -and $null -eq $revoked.participants -and
        $null -eq $deletedRead.messages -and $null -eq $removedRead.messages -and
        $null -eq $deletedRead.participants -and $null -eq $removedRead.participants -and
        $beforeRemove.agentParticipantPresent -eq $true -and (Test-OqSameSource $beforeRemove $removedRead) -and
        $removedRead.sourceRevision -gt $beforeRemove.sourceRevision -and
        $poison.Status -eq 409 -and $poisonBefore.signal.tenantId -ceq $manifest.tenantId -and
        (Same-Signal $poisonBefore.signal $poisonAfter.signal) -and
        $poisonAfter.acknowledgedSourceRevision -eq $poisonBefore.acknowledgedSourceRevision -and
        $null -eq $poisonBefore.acknowledgement -and $null -eq $poisonAfter.acknowledgement -and
        $poisonAfter.poisonCode -ceq 'source-or-receipt-conflict' -and
        (Test-OqRetainedPoisonPrefix $namespaceBefore $namespaceAfter $poisonBefore.signal $manifest.namespaceInstallationId) -and
        $null -eq $poisonRemote.acknowledgement) 'C4_DENIAL_POISON_MISMATCH' 'Cross-tenant/revoked denial or retained poison checkpoint was not independently proved.'
    Record-Lane 'C4' @{ PoisonCode = $poisonAfter.poisonCode; SourceRevision = $poisonAfter.signal.sourceRevision;
        RetainedAcknowledgedRevision = $poisonAfter.acknowledgedSourceRevision; BeforeRemovalRevision = $beforeRemove.sourceRevision;
        AfterRemovalRevision = $removedRead.sourceRevision; RetainedAcknowledgedPrefix = $namespaceAfter.acknowledgedPrefix;
        PoisonPublicationOffset = $namespaceAfter.publicationOffset; LastIndexedOffset = $namespaceAfter.lastOffset }
}
catch {
    if ($evidence.Gates.Count -gt 0 -and $evidence.Gates[-1].Result -in @('BLOCKED', 'FAIL')) { throw }
    Fail 'LIVE_LANE_FAILURE' 'An authenticated preflight or C1-C4 response was malformed or failed an assertion.'
}

$evidence.Result = 'PASS'
Save-Evidence
Write-Output "C1-C4 Live verification passed against $head. Evidence: $runPath/live-evidence.json"
