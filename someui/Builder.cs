using System.Xml;

namespace someui;

public static class Builder
{
    public static void BuildFromXmlString(string xml)
    {
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        
        foreach (var node in doc.ChildNodes)
        {
            
        }
    }
}