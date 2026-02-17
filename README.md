# CATIA V5 Automation Framework

Framework modular para automação CATIA V5 com C#: extração de BOM, captura de imagens isométricas e exportação para Excel.

> **Interface gráfica (estilo CATIA):** execute **CATIAAutomation.UI.exe**, não o .exe do CLI.  
> Caminho: `CATIAAutomation.UI\bin\x86\Debug\net48\CATIAAutomation.UI.exe`  
> O programa de console (menu 1/2/3) é o **CLI**; a janela com botões e log é a **UI WPF**.

## Estrutura

- **CATIAAutomation.Core** – Biblioteca principal (conexão CATIA, BOM, imagens, Excel)
- **CATIAAutomation.UI** – Interface WPF (recomendada)
- **CATIAAutomation.CLI** – Interface linha de comando
- **Config** – `settings.json` (imagens, Excel, CATIA, log)
- **Output** – Arquivos gerados (Excel, imagens temporárias)
- **Logs** – Logs de execução

## Como usar (UI WPF)

1. **Abrir o CATIA V5** e deixá-lo em execução.
2. **Abrir um arquivo** `.CATProduct` (produto/assembly) ou `.CATPart` (peça) no CATIA.
3. **Executar a aplicação:**
   - **UI:** `CATIAAutomation.UI\bin\x86\Debug\net48\CATIAAutomation.UI.exe`
   - Ou definir **CATIAAutomation.UI** como projeto de inicialização no Visual Studio e pressionar F5.
4. Na janela **CATIA V5 Automation Framework**, clicar em **▶ Exportar BOM**.
5. Acompanhar o progresso na barra e o log em tempo real. Ao final, o Excel será gerado em `Output\BOM_Export_[timestamp].xlsx`.

### Interface (estilo CATIA)

- **Cabeçalho azul claro** – Título e subtítulo (como nos diálogos do CATIA)
- **Botão "▶ Exportar BOM"** – Inicia a exportação (desabilitado durante a execução)
- **Botão "Configurações"** – Exibe resumo das configurações no log
- **Barra de progresso** – 0–100% por etapa
- **Status** – Etapa atual (Conectando, Extraindo BOM, etc.)
- **Log** – Saída em tempo real (fundo claro, texto escuro, fonte Consolas)

## Como usar (CLI)

1. CATIA aberto com um `.CATProduct` ou `.CATPart` aberto.
2. Executar: `CATIAAutomation.CLI\bin\x86\Debug\net48\CATIAAutomation.CLI.exe`
3. Opção **1** – Exportar BOM.

## Build

- Sempre compilar em **x86** (CATIA V5 é 32-bit). No Visual Studio, selecionar **Debug | x86** (ou **Release | x86**).
- Pela linha de comando: `dotnet build -c Debug` (a solução está configurada para gerar x86).

## Troubleshooting

| Problema | Solução |
|----------|--------|
| **"CATIA não encontrado"** | Garantir que o CATIA V5 está aberto antes de rodar o app. Fechar e reabrir o CATIA se necessário. |
| **"Nenhum arquivo .CATProduct ou .CATPart aberto"** | Abrir um documento de produto ou peça no CATIA (não deixar só a tela inicial). |
| **"Não foi possível conectar ao CATIA"** | Executar o **.exe em x86** (`bin\x86\Debug\net48\`). Não usar o build Any CPU em `bin\Debug\net48\`. |
| **Barra de progresso não atualiza / UI trava** | A UI usa eventos no thread da interface. Se o CATIA travar, a aplicação pode ficar lenta; aguardar ou encerrar o processo. |
| **Excel não gerado** | Verificar permissão de escrita na pasta `Output` (ou a definida em `Config/settings.json`). Não é necessário ter o Excel instalado (usa ClosedXML). |
| **.exe não atualiza após mudanças** | Fazer **Rebuild** e executar o .exe da pasta que foi efetivamente atualizada (`bin\x86\Debug\net48\` ao usar x86). |

## Detecção de documento

- **CATProduct** – BOM recursiva (todos os subprodutos e peças).
- **CATPart** – BOM com um único item (a peça atual).
- Se não houver documento aberto ou o documento não for Product/Part, é exibida a mensagem: *"Nenhum arquivo .CATProduct ou .CATPart aberto no CATIA"*.

## Configuração

Editar `Config/settings.json`:

- **ImageSettings** – Largura, altura, formato, pasta temporária das imagens.
- **ExcelSettings** – Pasta de saída, padrão do nome do arquivo, largura da coluna de imagem.
- **CATIASettings** – Versão mínima, timeout.
- **LogSettings** – Nível de log, pasta de logs.

## Screenshots

A UI utiliza tema escuro inspirado no CATIA: fundo cinza (#2D2D30), cabeçalho e botão principal em azul (#0078D7), área de log em fundo #1E1E1E com texto Consolas #D4D4D4. Para capturas de tela, execute a UI e faça um print da janela principal após clicar em "Exportar BOM".
