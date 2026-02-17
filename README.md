# 🔧 CATIA V5 Automation Framework

Modern C# .NET framework for automating repetitive tasks in CATIA V5 through COM automation. Built for engineers, designers, and manufacturing consultancies.

![License](https://img.shields.io/badge/license-MIT-blue.svg)
![.NET](https://img.shields.io/badge/.NET-Framework%204.8-purple.svg)
![CATIA](https://img.shields.io/badge/CATIA-V5%20R19+-orange.svg)
![Platform](https://img.shields.io/badge/platform-Windows-lightgrey.svg)

## ✨ Features

- ✅ **BOM Extraction** - Hierarchical bill of materials from CATProduct assemblies
- ✅ **Automated Image Capture** - Isometric screenshots of all components
- ✅ **Excel Export** - Professional reports with embedded images and properties
- ✅ **Modern WPF UI** - CATIA-styled interface with real-time progress tracking
- ✅ **Modular Architecture** - Extensible framework for custom macros
- 🚧 **Mass Operations** - Batch rename, property validation (coming soon)

## 🎯 Use Cases

Perfect for:
- Manufacturing engineers automating BOM generation
- Design teams standardizing part documentation
- Consultancies building custom CATIA workflows
- Companies reducing manual CAD tasks by 80%+

## 🚀 Quick Start

### Prerequisites
- **CATIA V5** R19 or later
- **Windows** 10/11 (64-bit)
- **.NET Framework** 4.8 or later

### Installation

1. **Clone the repository**
```bash
git clone https://github.com/YOUR_USERNAME/catia-v5-automation-framework.git
cd catia-v5-automation-framework
```

2. **Build the solution**
```bash
dotnet build CATIAAutomation.sln --configuration Release
```

3. **Run the application**
```bash
cd CATIAAutomation.UI/bin/Release/net48
./CATIAAutomation.UI.exe
```

### Usage

1. Open **CATIA V5** and load a `.CATProduct` or `.CATPart` file
2. Launch **CATIAAutomation.UI.exe**
3. Click **"▶ Exportar BOM"**
4. Wait for progress bar to complete
5. Find your Excel report in `./Output/` folder

## 📂 Project Structure

```
catia-v5-automation-framework/
├── CATIAAutomation.Core/       # Core automation library
│   ├── CATIA/                  # COM automation logic
│   ├── Excel/                  # Excel generation
│   ├── Models/                 # Data models
│   └── Workflow/               # Orchestration
├── CATIAAutomation.UI/         # WPF user interface
├── Config/                     # Configuration files
├── Output/                     # Generated reports
└── Logs/                       # Execution logs
```

## 🛠️ Technology Stack

- **Language:** C# (.NET Framework 4.8)
- **UI:** WPF (Windows Presentation Foundation)
- **CATIA Integration:** COM Automation
- **Excel Generation:** ClosedXML (no Office required)
- **Logging:** Serilog
- **Configuration:** JSON

## 📖 Documentation

### Available Macros

1. **BOM Exporter** ✅  
   Extracts complete bill of materials with:
   - Hierarchical part structure
   - Part numbers and revisions
   - Isometric images (800x600px)
   - Custom properties
   - Excel export with embedded images

**Coming Soon:**
- Mass Renamer - Batch rename parts with patterns
- Property Validator - Check compliance against standards
- Drawing Generator - Auto-create technical drawings

### Configuration

Edit `Config/settings.json` to customize:
- Image resolution and format
- Excel output template
- CATIA connection timeout
- Log level

Example:

```json
{
  "ImageSettings": {
    "Width": 800,
    "Height": 600,
    "Format": "PNG"
  },
  "ExcelSettings": {
    "OutputFolder": ".\\Output",
    "FileNamePattern": "BOM_Export_{timestamp}.xlsx"
  }
}
```

## 🐛 Troubleshooting

### "CATIA não está aberto"
**Solution:** Start CATIA V5 before running the automation tool.

### "Nenhum documento aberto"
**Solution:** Load a `.CATProduct` or `.CATPart` file in CATIA first.

### "Erro ao capturar imagem"
**Solution:** Ensure the component is visible in the CATIA viewport.

### Build Errors
**Solution:** Install Visual Studio Build Tools and .NET Framework 4.8 SDK. Build in **x86** (CATIA is 32-bit): `dotnet build CATIAAutomation.sln -c Release /p:Platform=x86`

## 💼 For Consultancies & Businesses

This framework is designed to be **extended** with custom macros for your specific workflows.

**Need custom automation?**
- Proprietary macro development
- Integration with PLM/ERP systems
- Training and support
- On-site deployment

📧 Contact: [your-email@example.com]

## 🤝 Contributing

Contributions are welcome!

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-macro`)
3. Commit your changes (`git commit -m 'Add amazing macro'`)
4. Push to the branch (`git push origin feature/amazing-macro`)
5. Open a Pull Request

Please ensure:
- Code follows existing style
- All tests pass
- Documentation is updated

## 📄 License

This project is licensed under the **MIT License** - see the [LICENSE](LICENSE) file for details.

## 🌟 Acknowledgments

- Built with ❤️ for the CATIA engineering community
- Inspired by the need to eliminate repetitive CAD tasks
- Powered by [Claude AI](https://claude.ai) and [Cursor](https://cursor.sh)

## 📊 Stats & Roadmap

![GitHub stars](https://img.shields.io/github/stars/YOUR_USERNAME/catia-v5-automation-framework)
![GitHub forks](https://img.shields.io/github/forks/YOUR_USERNAME/catia-v5-automation-framework)
![GitHub issues](https://img.shields.io/github/issues/YOUR_USERNAME/catia-v5-automation-framework)

**Roadmap:**
- [x] BOM Exporter with images
- [x] WPF UI with progress tracking
- [ ] Mass Renamer macro
- [ ] Property Validator macro
- [ ] Drawing Generator macro
- [ ] Plugin system for custom macros
- [ ] Cloud export (Google Sheets, SharePoint)

---

⭐ **Star this repo** if it helped you eliminate repetitive CATIA tasks!

🐛 **Report issues** to help improve the framework

📢 **Share** with your engineering team
