' =============================================================================
' CATIA BOM Export - Macro VBScript
' Executa DENTRO do CATIA (Tools > Macro > Run) - compatível com todas as versões
' Extrai BOM e exporta para Excel
' =============================================================================

Option Explicit

Sub CATMain()
    On Error Resume Next
    
    Dim catia, doc, rootProduct
    Dim outputPath, excelApp, wb, ws, row, item
    Dim products, i, count, level
    
    ' Obter aplicação CATIA (já estamos dentro dela)
    Set catia = GetObject(, "CATIA.Application")
    If catia Is Nothing Then
        MsgBox "Erro: Não foi possível obter a aplicação CATIA.", vbCritical
        Exit Sub
    End If
    
    ' Obter documento ativo
    Set doc = catia.ActiveDocument
    If doc Is Nothing Then
        MsgBox "Nenhum documento aberto. Abra um produto ou peça.", vbExclamation
        Exit Sub
    End If
    
    ' Obter produto raiz (Product ou Part)
    Set rootProduct = Nothing
    On Error Resume Next
    Set rootProduct = doc.Product
    If rootProduct Is Nothing Then Set rootProduct = doc.Part
    On Error GoTo 0
    
    If rootProduct Is Nothing Then
        MsgBox "O documento não contém um produto ou peça.", vbExclamation
        Exit Sub
    End If
    
    ' Caminho de saída (Meus Documentos)
    Dim timestamp
    timestamp = Year(Now) & Right("0" & Month(Now), 2) & Right("0" & Day(Now), 2) & "_" & Right("0" & Hour(Now), 2) & Right("0" & Minute(Now), 2) & Right("0" & Second(Now), 2)
    outputPath = CreateObject("WScript.Shell").SpecialFolders("MyDocuments") & "\BOM_Export_" & timestamp & ".xlsx"
    
    ' Criar Excel
    Set excelApp = CreateObject("Excel.Application")
    If excelApp Is Nothing Then
        MsgBox "Excel não encontrado. Instale o Microsoft Excel.", vbCritical
        Exit Sub
    End If
    
    excelApp.Visible = True
    excelApp.DisplayAlerts = False
    
    Set wb = excelApp.Workbooks.Add
    Set ws = wb.Sheets(1)
    ws.Name = "BOM Export"
    
    ' Cabeçalhos
    ws.Cells(1, 1).Value = "Nível"
    ws.Cells(1, 2).Value = "Nome"
    ws.Cells(1, 3).Value = "PartNumber"
    ws.Cells(1, 4).Value = "Revision"
    ws.Cells(1, 5).Value = "Caminho"
    ws.Range("A1:E1").Font.Bold = True
    ws.Range("A1:E1").Interior.Color = 12632256 ' Azul claro
    
    row = 2
    Call ExtractBOMRecursive(rootProduct, 0, ws, row)
    
    ws.Columns("A:E").AutoFit
    wb.SaveAs outputPath, 51 ' xlOpenXMLWorkbook
    MsgBox "BOM exportada com sucesso!" & vbCrLf & outputPath, vbInformation
    
    excelApp.DisplayAlerts = True
End Sub

Sub ExtractBOMRecursive(product, level, ws, ByRef row)
    On Error Resume Next
    
    Dim itemName, partNumber, revision, filePath, refProduct, parent
    Dim products, i, count
    
    itemName = "Sem nome"
    partNumber = ""
    revision = ""
    filePath = ""
    
    On Error Resume Next
    itemName = product.Name
    If Err.Number <> 0 Then itemName = "Sem nome"
    On Error Resume Next
    partNumber = product.PartNumber
    On Error Resume Next
    revision = product.Revision
    On Error Resume Next
    Set refProduct = product.ReferenceProduct
    If Not refProduct Is Nothing Then
        Set parent = refProduct.Parent
        If Not parent Is Nothing Then filePath = parent.FullName
    End If
    On Error GoTo 0
    
    Dim indent
    indent = String(level * 2, " ")
    If level > 0 Then indent = indent & "└─ "
    
    ws.Cells(row, 1).Value = level
    ws.Cells(row, 2).Value = indent & itemName
    ws.Cells(row, 3).Value = partNumber
    ws.Cells(row, 4).Value = revision
    ws.Cells(row, 5).Value = filePath
    
    row = row + 1
    
    On Error Resume Next
    Set products = product.Products
    If Not products Is Nothing Then
        count = products.Count
        For i = 1 To count
            Dim childProduct
            Set childProduct = products.Item(i)
            If Not childProduct Is Nothing Then
                Call ExtractBOMRecursive(childProduct, level + 1, ws, row)
            End If
        Next
    End If
    On Error GoTo 0
End Sub
