param([string]$Servidor='.\SQLEXPRESS',[string]$BaseOrigen='VideoCableDb',[switch]$SoloConfiguracion)
$ErrorActionPreference='Stop'
$exportRoot=Split-Path -Parent $PSScriptRoot
$exportDirectory=Join-Path $exportRoot '.local-migration\sql2019'
New-Item -ItemType Directory -Path $exportDirectory -Force | Out-Null
$smoDirectory='C:\Program Files (x86)\Microsoft SQL Server Management Studio 20\Common7\IDE'
[void][System.Reflection.Assembly]::LoadFrom((Join-Path $smoDirectory 'Extensions\Application\System.Runtime.CompilerServices.Unsafe.dll'))
$resolveAssembly=[System.ResolveEventHandler]{param($sender,$eventArgs)
    $name=(New-Object System.Reflection.AssemblyName($eventArgs.Name)).Name+'.dll'
    foreach($folder in @($smoDirectory,(Join-Path $smoDirectory 'Extensions\Application'))){
        $candidate=Join-Path $folder $name
        if(Test-Path -LiteralPath $candidate){return [System.Reflection.Assembly]::LoadFrom($candidate)}
    }
    return $null
}
[AppDomain]::CurrentDomain.add_AssemblyResolve($resolveAssembly)
foreach($dependency in @('System.Runtime.CompilerServices.Unsafe.dll','System.Memory.dll','System.Buffers.dll','System.Threading.Tasks.Extensions.dll','Microsoft.Data.SqlClient.dll')) {
    $dependencyPath=Join-Path $smoDirectory $dependency
    if(Test-Path -LiteralPath $dependencyPath){[void][System.Reflection.Assembly]::LoadFrom($dependencyPath)}
}
foreach($assembly in @('Microsoft.SqlServer.ConnectionInfo.dll','Microsoft.SqlServer.Management.Sdk.Sfc.dll','Microsoft.SqlServer.SqlEnum.dll','Microsoft.SqlServer.Smo.dll')) {
    Add-Type -Path (Join-Path $smoDirectory $assembly)
}
$exportServer=New-Object Microsoft.SqlServer.Management.Smo.Server($Servidor)
$exportServer.ConnectionContext.StatementTimeout=300
$exportDb=$exportServer.Databases[$BaseOrigen]
if($null -eq $exportDb){throw 'La base de origen no existe.'}
$tables=@($exportDb.Tables | Where-Object {!$_.IsSystemObject} | Sort-Object Schema,Name)
$options=New-Object Microsoft.SqlServer.Management.Smo.ScriptingOptions
$options.TargetServerVersion=[Microsoft.SqlServer.Management.Smo.SqlServerVersion]::Version150
$options.TargetDatabaseEngineEdition=[Microsoft.SqlServer.Management.Common.DatabaseEngineEdition]::Express
$options.SchemaQualify=$true
$options.ScriptSchema=$true
$options.ScriptData=$false
$options.DriPrimaryKey=$true
$options.DriUniqueKeys=$true
$options.DriChecks=$true
$options.DriDefaults=$true
$options.DriForeignKeys=$false
$options.Indexes=$true
$options.Triggers=$false
$options.NoCollation=$false
$options.AnsiPadding=$false
$options.IncludeDatabaseContext=$false
$options.ScriptBatchTerminator=$false
$tablasConDatos=@('__EFMigrationsHistory','AnotacionesConexionMapa','CajasDistribucion','CertificadosEmpresa','Clientes','ConexionesCaja','ElementosMapaImportados','Empresas','ImportacionesMapa','PuntosVenta','ServiciosPlan','ServiciosPrecio')
$nombreArchivo=if($SoloConfiguracion){'VideoCableDb_SQL2019_LIMPIA.sql'}else{'VideoCableDb_SQL2019.sql'}
$path=Join-Path $exportDirectory $nombreArchivo
$writer=New-Object System.IO.StreamWriter($path,$false,(New-Object System.Text.UTF8Encoding($true)))
function Write-Batch([string]$batch){$writer.WriteLine($batch);$writer.WriteLine('GO')}
function Table-Name($table){return '['+$table.Schema.Replace(']',']]')+'].['+$table.Name.Replace(']',']]')+']'}
try {
    $writer.WriteLine('-- VideoCableDb: estructura y datos. Destino SQL Server 2019 Express.')
    if($SoloConfiguracion){$writer.WriteLine('-- Inicio limpio: sin facturas, cobros, deuda, cajas diarias, suscripciones, reclamos ni tokens. Sin clientes DEMO.')}
    $writer.WriteLine('-- Ejecutar con sqlcmd -b o SSMS en modo SQLCMD.')
    $writer.WriteLine(':setvar BaseDestino "VideoCableDb"')
    $writer.WriteLine('-- No reemplaza una base existente. Incluye datos personales y secretos cifrados.')
    $writer.WriteLine(':ON ERROR EXIT')
    Write-Batch @'
USE [master];
IF DB_ID(N'$(BaseDestino)') IS NOT NULL
    THROW 50000, 'La base destino ya existe. La importacion fue detenida.', 1;
'@
    Write-Batch ('CREATE DATABASE [$(BaseDestino)] COLLATE '+$exportDb.Collation+';')
    Write-Batch 'ALTER DATABASE [$(BaseDestino)] SET COMPATIBILITY_LEVEL=150;'
    Write-Batch @'
USE [$(BaseDestino)];
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
BEGIN TRANSACTION;
'@
    foreach($table in $tables){foreach($batch in $table.Script($options)){Write-Batch $batch}}
    foreach($table in $tables){Write-Batch ('ALTER TABLE '+(Table-Name $table)+' NOCHECK CONSTRAINT ALL;')}
    $data=New-Object Microsoft.SqlServer.Management.Smo.Scripter($exportServer)
    $data.Options.TargetServerVersion=[Microsoft.SqlServer.Management.Smo.SqlServerVersion]::Version150
    $data.Options.ScriptSchema=$false
    $data.Options.ScriptData=$true
    $data.Options.SchemaQualify=$true
    $data.Options.IncludeDatabaseContext=$false
    foreach($table in $tables){
        if($SoloConfiguracion -and $table.Name -notin $tablasConDatos){continue}
        foreach($batch in $data.EnumScript([Microsoft.SqlServer.Management.Sdk.Sfc.Urn[]]@($table.Urn))){Write-Batch $batch}
    }
    if($SoloConfiguracion){Write-Batch @'
UPDATE dbo.ConexionesCaja SET ClienteId=NULL WHERE ClienteId IN (SELECT Id FROM dbo.Clientes WHERE Nombre LIKE N'DEMO - %');
DELETE FROM dbo.Clientes WHERE Nombre LIKE N'DEMO - %';
'@}
    foreach($table in $tables){
        foreach($fk in $table.ForeignKeys){foreach($batch in $fk.Script($options)){Write-Batch $batch}}
        foreach($trigger in $table.Triggers){foreach($batch in $trigger.Script($options)){Write-Batch $batch}}
        Write-Batch ('ALTER TABLE '+(Table-Name $table)+' WITH CHECK CHECK CONSTRAINT ALL;')
    }
    $objects=$exportServer.ConnectionContext.ExecuteWithResults("SELECT o.name,s.name AS Esquema,o.type FROM [$BaseOrigen].sys.objects o JOIN [$BaseOrigen].sys.schemas s ON s.schema_id=o.schema_id WHERE o.is_ms_shipped=0 AND o.type IN ('V','P');").Tables[0]
    foreach($object in $objects.Rows){
        if(([string]$object['type']).Trim() -eq 'V'){$smoObject=$exportDb.Views.Item([string]$object['name'],[string]$object['Esquema'])}
        else{$smoObject=$exportDb.StoredProcedures.Item([string]$object['name'],[string]$object['Esquema'])}
        if($null -eq $smoObject){throw ('No se pudo exportar el objeto '+$object['name'])}
        foreach($batch in $smoObject.Script($options)){Write-Batch $batch}
    }
    $identity=$exportServer.ConnectionContext.ExecuteWithResults("SELECT OBJECT_SCHEMA_NAME(object_id,DB_ID('$BaseOrigen')) AS Esquema,OBJECT_NAME(object_id,DB_ID('$BaseOrigen')) AS Tabla,last_value FROM [$BaseOrigen].sys.identity_columns WHERE last_value IS NOT NULL;").Tables[0]
    foreach($row in $identity.Rows){
        if($SoloConfiguracion -and $row.Tabla -notin $tablasConDatos){continue}
        $qualified='['+$row.Esquema.Replace(']',']]')+'].['+$row.Tabla.Replace(']',']]')+']'
        Write-Batch ("DBCC CHECKIDENT (N'$qualified', RESEED, "+$row.last_value+") WITH NO_INFOMSGS;")
    }
    $counts=@()
    foreach($table in $tables){
        $count=$exportServer.ConnectionContext.ExecuteScalar('SELECT COUNT_BIG(*) FROM ['+$BaseOrigen+'].'+(Table-Name $table))
        if($SoloConfiguracion -and $table.Name -notin $tablasConDatos){$count=0}
        if($SoloConfiguracion -and $table.Name -eq 'Clientes'){$count=$exportServer.ConnectionContext.ExecuteScalar("SELECT COUNT_BIG(*) FROM [$BaseOrigen].dbo.Clientes WHERE Nombre NOT LIKE N'DEMO - %'")}
        $counts+=[pscustomobject]@{Tabla=(Table-Name $table);Filas=$count}
        Write-Batch ("IF (SELECT COUNT_BIG(*) FROM "+(Table-Name $table)+") <> $count THROW 50001, 'Cantidad de filas incorrecta en "+$table.Name+".', 1;")
    }
    Write-Batch "DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS;"
    Write-Batch "COMMIT TRANSACTION; PRINT 'Importacion completa. Recargar el certificado ARCA en el equipo destino.';"
    $nombreConteos=if($SoloConfiguracion){'filas-destino-limpio.csv'}else{'filas-origen.csv'}
    $counts | Export-Csv (Join-Path $exportDirectory $nombreConteos) -NoTypeInformation -Encoding UTF8
}
finally{$writer.Dispose();$exportServer.ConnectionContext.Disconnect()}
Write-Output ('Script: '+$path)
Write-Output ('Tablas: '+$tables.Count)
Write-Output ('Bytes: '+(Get-Item -LiteralPath $path).Length)
