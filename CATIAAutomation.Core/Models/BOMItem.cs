using System.Collections.Generic;

namespace CATIAAutomation.Core.Models
{
    /// <summary>
    /// Modelo de dados para item da Bill of Materials (BOM).
    /// </summary>
    public class BOMItem
    {
        public string Name { get; set; }
        public int Level { get; set; }
        public string PartNumber { get; set; }
        public string Revision { get; set; }
        public string FilePath { get; set; }
        public string ImagePath { get; set; }
        public Dictionary<string, string> CustomProperties { get; set; }
        public List<BOMItem> Children { get; set; }

        public BOMItem()
        {
            CustomProperties = new Dictionary<string, string>();
            Children = new List<BOMItem>();
        }

        /// <summary>
        /// Retorna o nome com indentação visual baseada no nível hierárquico.
        /// </summary>
        public string GetIndentedName()
        {
            string indent = new string(' ', Level * 2);
            return Level > 0 ? $"{indent}└─ {Name}" : Name;
        }
    }
}
