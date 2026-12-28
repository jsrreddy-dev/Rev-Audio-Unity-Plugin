using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RevAudio.Tests
{
    public class GuideTests
    {
        static readonly string Root = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(RevEngine).Assembly).resolvedPath;

        static string Page(string name) => File.ReadAllText(Path.Combine(Root, "Documentation~", name));

        [Test]
        public void EverySettingIsDocumented([Values(typeof(RevEngine), typeof(RevCarSound), typeof(RevNoiseMix))] Type type)
        {
            string guide = Page("settings.md").ToLowerInvariant();
            foreach (var f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                bool shown = (f.IsPublic || f.IsDefined(typeof(SerializeField))) && !f.IsDefined(typeof(HideInInspector)) && !f.IsDefined(typeof(NonSerializedAttribute));
                if (!shown || f.FieldType == typeof(RevNoiseMix)) continue;
                string name = f.Name == "sound" ? "Car Sound" : ObjectNames.NicifyVariableName(f.Name);
                StringAssert.Contains($"| **{name.ToLowerInvariant()}** |", guide, name);
            }
        }

        [Test]
        public void EveryPublicMemberIsDocumented([Values(typeof(RevEngine), typeof(RevCarSound), typeof(RevAudioSettings), typeof(RevNoiseMix))] Type type)
        {
            string guide = Page("code.md");
            foreach (var m in type.GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                if (m is ConstructorInfo || m is MethodInfo method && method.IsSpecialName) continue;
                Assert.IsTrue(Regex.IsMatch(guide, $@"`{m.Name}\b"), $"{type.Name}.{m.Name}");
            }
        }

        [Test]
        public void GuideHtmlIsUpToDate()
        {
            string docs = Path.Combine(Root, "Documentation~");
            var files = Directory.GetFiles(docs, "*.md").OrderBy(Path.GetFileName, StringComparer.Ordinal).Append(Path.Combine(docs, "guide", "build.py")).Append(Path.Combine(docs, "guide", "template.html"));
            byte[] all = System.Text.Encoding.UTF8.GetBytes(string.Concat(files.Select(f => File.ReadAllText(f).Replace("\r\n", "\n"))));
            string hash = BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(all)).Replace("-", "").ToLowerInvariant();
            StringAssert.Contains(hash, File.ReadAllText(RevAudioMenu.GuidePath), "Run: python Documentation~/guide/build.py");
        }

        [Test]
        public void EveryLinkInTheGuideWorks()
        {
            var pages = Directory.GetFiles(Path.Combine(Root, "Documentation~"), "*.md").Append(Path.Combine(Root, "README.md"));
            foreach (string page in pages)
                foreach (Match link in Regex.Matches(File.ReadAllText(page), @"\]\((?!http)([^)#]*)(#[^)]*)?\)"))
                {
                    string target = link.Groups[1].Value == "" ? page : Path.Combine(Path.GetDirectoryName(page), link.Groups[1].Value);
                    Assert.IsTrue(File.Exists(target), $"{Path.GetFileName(page)} links to {link.Value}");
                    if (!link.Groups[2].Success) continue;
                    var headings = Regex.Matches(File.ReadAllText(target), @"^#+ (.+)$", RegexOptions.Multiline).Cast<Match>().Select(h => "#" + Regex.Replace(h.Groups[1].Value.Trim().ToLowerInvariant(), @"[^\w\- ]", "").Replace(' ', '-'));
                    CollectionAssert.Contains(headings, link.Groups[2].Value, Path.GetFileName(page));
                }
        }
    }
}
