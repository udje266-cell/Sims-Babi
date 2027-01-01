using System.Xml;
using SimsBabi.Core.Online;
using UnityEditor.Android;

namespace SimsBabi.EditorTools
{
    /// <summary>Déclare l'adresse babisims://compte/ dans l'APK : après Google, le bouton « Revenir dans le jeu » rouvre l'application (voir AccountScreen).</summary>
    public sealed class AndroidReturn : IPostGenerateGradleAndroidProject
    {
        const string Android = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = path + "/src/main/AndroidManifest.xml";
            var manifest = new XmlDocument();
            manifest.Load(file);
            foreach (XmlElement launcher in manifest.SelectNodes("/manifest/application/activity[intent-filter/category/@*[.='android.intent.category.LAUNCHER']]"))
            {
                launcher.SetAttribute("exported", Android, "true");
                XmlElement filter = manifest.CreateElement("intent-filter");
                Add(filter, "action", "name", "android.intent.action.VIEW");
                Add(filter, "category", "name", "android.intent.category.DEFAULT");
                Add(filter, "category", "name", "android.intent.category.BROWSABLE");
                Add(filter, "data", "scheme", AccountLink.AppScheme).SetAttribute("host", Android, "compte");
                launcher.AppendChild(filter);
            }
            manifest.Save(file);
        }

        static XmlElement Add(XmlElement parent, string name, string attribute, string value)
        {
            XmlElement child = parent.OwnerDocument.CreateElement(name);
            child.SetAttribute(attribute, Android, value);
            parent.AppendChild(child);
            return child;
        }
    }
}
