Add-Type -AssemblyName System.IO.Compression

$repoRoot = Split-Path -Parent $PSScriptRoot
$templatesDir = Join-Path $repoRoot 'templates'
New-Item -ItemType Directory -Force -Path $templatesDir | Out-Null
$xlsxPath = Join-Path $templatesDir 'school_onboarding_import_templates.xlsx'
if (Test-Path -LiteralPath $xlsxPath) {
  Remove-Item -LiteralPath $xlsxPath -Force
}

$studentHeaders = @(
  'AdmissionNumber', 'FirstName', 'LastName', 'RollNumber', 'Class', 'Section',
  'DateOfBirth', 'Gender', 'GuardianName', 'GuardianRelationship', 'GuardianMobile', 'Address'
)
$staffHeaders = @('EmployeeCode', 'FirstName', 'LastName', 'Email', 'Mobile', 'Role', 'Designation')
$guardianHeaders = @('Mobile', 'FirstName', 'LastName', 'Email', 'Address')

[System.IO.File]::WriteAllText(
  (Join-Path $templatesDir 'students_import_template.csv'),
  (($studentHeaders -join ',') + "`r`n"),
  [System.Text.UTF8Encoding]::new($true))
[System.IO.File]::WriteAllText(
  (Join-Path $templatesDir 'staff_import_template.csv'),
  (($staffHeaders -join ',') + "`r`n"),
  [System.Text.UTF8Encoding]::new($true))
[System.IO.File]::WriteAllText(
  (Join-Path $templatesDir 'guardians_import_template.csv'),
  (($guardianHeaders -join ',') + "`r`n"),
  [System.Text.UTF8Encoding]::new($true))

function ConvertTo-XmlText([string]$Value) {
  [System.Security.SecurityElement]::Escape($Value)
}

function New-InlineCell([string]$Reference, [string]$Value, [int]$Style = 0) {
  $styleAttribute = if ($Style -gt 0) { " s=`"$Style`"" } else { '' }
  $escapedValue = ConvertTo-XmlText $Value
  "<c r=`"$Reference`" t=`"inlineStr`"$styleAttribute><is><t xml:space=`"preserve`">$escapedValue</t></is></c>"
}

function Add-ZipXml($Archive, [string]$Name, [string]$Content) {
  $entry = $Archive.CreateEntry($Name, [System.IO.Compression.CompressionLevel]::Optimal)
  $writer = [System.IO.StreamWriter]::new($entry.Open(), [System.Text.UTF8Encoding]::new($false))
  $writer.Write($Content)
  $writer.Dispose()
}

$instructionRows = @(
  @('School onboarding import templates', ''),
  @('Important', 'The backend accepts CSV only. Fill one entity sheet, then use Save As > CSV UTF-8. Upload each CSV separately. The in-app CSV wizard is currently a visual prototype and is not wired to the import API.'),
  @('Students: required', 'AdmissionNumber, FirstName, LastName, Class, Section. Fill DateOfBirth as well: blank dates currently default to 2015-01-01 during commit.'),
  @('Students: class and section', 'Class and Section are matched by name and created automatically when missing. Use consistent names (for example, Class 1 and A) across student rows.'),
  @('Students: guardians', 'GuardianName, GuardianRelationship, and GuardianMobile are optional. If GuardianMobile is supplied, import creates or finds that guardian and links them to the student.'),
  @('Staff: required', 'EmployeeCode, FirstName, LastName, Email, Mobile. Accepted Role values: Teacher, SchoolAdmin, Principal, Accountant, Staff, Librarian, Clerk. Unknown roles silently become Teacher.'),
  @('Guardians: required', 'Mobile, FirstName, LastName. Guardian import creates or updates contact records but does not link them to a student. Use the student sheet to create a student link.'),
  @('Parent PIN login', 'These imports do not provision a parent login identity or PIN. Parent account and PIN setup is a separate workflow.'),
  @('Phone numbers', 'Use a 10-digit Indian mobile starting 6–9, or +91 followed by 10 digits. Keep phone columns as text to preserve +91.'),
  @('Duplicates and limits', 'AdmissionNumber and EmployeeCode must be unique within each file. Guardian Mobile must be unique within its file. Backend limit: 5 MB and 5,000 data rows per upload.'),
  @('Data safety', 'Use real school data only in the secured import workflow. These sheets are blank and contain no personal records.')
)

$instructionsXml = '<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetViews><sheetView workbookViewId="0"><pane ySplit="1" topLeftCell="A2" activePane="bottomLeft" state="frozen"/></sheetView></sheetViews><cols><col min="1" max="1" width="30" customWidth="1"/><col min="2" max="2" width="115" customWidth="1"/></cols><sheetData>'
for ($index = 0; $index -lt $instructionRows.Count; $index++) {
  $rowNumber = $index + 1
  $firstStyle = if ($index -eq 0) { 1 } else { 0 }
  $cells = (New-InlineCell "A$rowNumber" $instructionRows[$index][0] $firstStyle) +
    (New-InlineCell "B$rowNumber" $instructionRows[$index][1])
  $instructionsXml += "<row r=`"$rowNumber`">$cells</row>"
}
$instructionsXml += '</sheetData><autoFilter ref="A1:B11"/></worksheet>'

function New-TemplateSheet([string[]]$Headers, [string]$Kind) {
  $lastColumn = [char](64 + $Headers.Count)
  $columnsXml = '<cols>'
  for ($index = 0; $index -lt $Headers.Count; $index++) {
    $columnNumber = $index + 1
    $header = $Headers[$index]
    $width = if ($header -match 'Address|Designation|AdmissionNumber|EmployeeCode') { 25 } elseif ($header -match 'Mobile|Email') { 24 } else { 18 }
    $styleAttribute = if ($header -eq 'DateOfBirth') { ' style="2"' } elseif ($header -match 'Mobile|AdmissionNumber|EmployeeCode|RollNumber') { ' style="3"' } else { '' }
    $columnsXml += "<col min=`"$columnNumber`" max=`"$columnNumber`" width=`"$width`" customWidth=`"1`"$styleAttribute/>"
  }
  $columnsXml += '</cols>'

  $headerCells = ''
  for ($index = 0; $index -lt $Headers.Count; $index++) {
    $columnLetter = [char](65 + $index)
    $headerCells += New-InlineCell "$columnLetter`1" $Headers[$index] 1
  }

  $validations = @()
  if ($Kind -eq 'Students') {
    $validations += '<dataValidation type="list" allowBlank="1" showErrorMessage="1" sqref="H2:H5001"><formula1>"Male,Female,Other"</formula1></dataValidation>'
    $validations += '<dataValidation type="list" allowBlank="1" showErrorMessage="1" sqref="J2:J5001"><formula1>"Father,Mother,Guardian,Other"</formula1></dataValidation>'
    $validations += '<dataValidation type="date" operator="between" allowBlank="1" showErrorMessage="1" sqref="G2:G5001"><formula1>DATE(1900,1,1)</formula1><formula2>DATE(2100,12,31)</formula2></dataValidation>'
  }
  elseif ($Kind -eq 'Staff') {
    $validations += '<dataValidation type="list" allowBlank="1" showErrorMessage="1" sqref="F2:F5001"><formula1>"Teacher,SchoolAdmin,Principal,Accountant,Staff,Librarian,Clerk"</formula1></dataValidation>'
  }
  $validationXml = if ($validations.Count -gt 0) { "<dataValidations count=`"$($validations.Count)`">$($validations -join '')</dataValidations>" } else { '' }
  "<worksheet xmlns=`"http://schemas.openxmlformats.org/spreadsheetml/2006/main`"><sheetViews><sheetView workbookViewId=`"0`"><pane ySplit=`"1`" topLeftCell=`"A2`" activePane=`"bottomLeft`" state=`"frozen`"/></sheetView></sheetViews>$columnsXml<sheetData><row r=`"1`">$headerCells</row></sheetData><autoFilter ref=`"A1:${lastColumn}5001`"/>$validationXml</worksheet>"
}

$contentTypes = @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/worksheets/sheet2.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/worksheets/sheet3.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/worksheets/sheet4.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>
'@
$rootRelationships = @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>
'@
$workbook = @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Instructions" sheetId="1" r:id="rId1"/><sheet name="Students" sheetId="2" r:id="rId2"/><sheet name="Staff" sheetId="3" r:id="rId3"/><sheet name="Guardians" sheetId="4" r:id="rId4"/></sheets></workbook>
'@
$workbookRelationships = @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet2.xml"/><Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet3.xml"/><Relationship Id="rId4" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet4.xml"/><Relationship Id="rId5" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>
'@
$styles = @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><numFmts count="2"><numFmt numFmtId="164" formatCode="yyyy-mm-dd"/><numFmt numFmtId="165" formatCode="@"/></numFmts><fonts count="2"><font><sz val="11"/><name val="Calibri"/></font><font><b/><color rgb="FFFFFFFF"/><sz val="11"/><name val="Calibri"/></font></fonts><fills count="3"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FF1F4E78"/><bgColor indexed="64"/></patternFill></fill></fills><borders count="2"><border/><border><left style="thin"><color rgb="FFD9E2F3"/></left><right style="thin"><color rgb="FFD9E2F3"/></right><top style="thin"><color rgb="FFD9E2F3"/></top><bottom style="thin"><color rgb="FFD9E2F3"/></bottom></border></borders><cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs><cellXfs count="4"><xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/><xf numFmtId="0" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment vertical="center" wrapText="1"/></xf><xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/><xf numFmtId="165" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/></cellXfs><cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles></styleSheet>
'@

$fileStream = [System.IO.File]::Open($xlsxPath, [System.IO.FileMode]::CreateNew)
$archive = [System.IO.Compression.ZipArchive]::new($fileStream, [System.IO.Compression.ZipArchiveMode]::Create)
Add-ZipXml $archive '[Content_Types].xml' $contentTypes
Add-ZipXml $archive '_rels/.rels' $rootRelationships
Add-ZipXml $archive 'xl/workbook.xml' $workbook
Add-ZipXml $archive 'xl/_rels/workbook.xml.rels' $workbookRelationships
Add-ZipXml $archive 'xl/styles.xml' $styles
Add-ZipXml $archive 'xl/worksheets/sheet1.xml' $instructionsXml
Add-ZipXml $archive 'xl/worksheets/sheet2.xml' (New-TemplateSheet $studentHeaders 'Students')
Add-ZipXml $archive 'xl/worksheets/sheet3.xml' (New-TemplateSheet $staffHeaders 'Staff')
Add-ZipXml $archive 'xl/worksheets/sheet4.xml' (New-TemplateSheet $guardianHeaders 'Guardians')
$archive.Dispose()
$fileStream.Dispose()
