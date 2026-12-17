using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using DBSCU.Models;

namespace DBSCU.Business
{
    /// <summary>
    /// Serialises the details of a specific account to XML and back (REQ 11).
    /// The concrete type is written as xsi:type="CurrentAccount" / "SavingsAccount".
    /// </summary>
    public static class AccountXmlSerializer
    {
        private static readonly XmlSerializer Serializer = new XmlSerializer(typeof(Account));

        public static string Serialize(Account account)
        {
            if (account == null) throw new ArgumentNullException("account");

            var settings = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) };
            using (var stream = new MemoryStream())
            {
                using (var writer = XmlWriter.Create(stream, settings))
                {
                    Serializer.Serialize(writer, account);
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        public static void SaveToFile(Account account, string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A file path is required.", "path");
            File.WriteAllText(path, Serialize(account), new UTF8Encoding(false));
        }

        public static Account Deserialize(string xml)
        {
            if (string.IsNullOrWhiteSpace(xml)) throw new ArgumentException("No XML was supplied.", "xml");
            using (var reader = new StringReader(xml))
            {
                return (Account)Serializer.Deserialize(reader);
            }
        }

        public static Account LoadFromFile(string path)
        {
            return Deserialize(File.ReadAllText(path));
        }

        /// <summary>A sensible default file name for exporting an account.</summary>
        public static string SuggestFileName(Account account)
        {
            return string.Format("Account_{0}_{1:yyyyMMdd_HHmmss}.xml", account.AccountNumber, DateTime.Now);
        }
    }
}
