using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptDirectory : ScriptClass
    {
        public ScriptDirectory() : base("Directory", isStatic: true)
        {
            this.AddStaticMethod("Exists", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str)
            }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                return new ScriptValue(Directory.Exists(path));
            });

            this.AddStaticMethod("CreateDirectory", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str)
            }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                DirectoryInfo info = Directory.CreateDirectory(path);
                return new ScriptValue(info.FullName);
            });

            this.AddStaticMethod("Delete", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str),
                new FnParameter("recursive", BasicTypes.Bool, new ScriptValue(false))
            }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                bool recursive = ScriptBool.AsCSharp(args[1].TryObject);
                Directory.Delete(path, recursive);
                return ScriptValue.Null;
            });

            this.AddStaticMethod("Move", new List<FnParameter>
            {
                new FnParameter("sourceDirName", BasicTypes.Str),
                new FnParameter("destDirName", BasicTypes.Str)
            }, args =>
            {
                string sourceDirName = ScriptStr.AsCSharp(args[0].TryObject);
                string destDirName = ScriptStr.AsCSharp(args[1].TryObject);
                Directory.Move(sourceDirName, destDirName);
                return ScriptValue.Null;
            });

            this.AddStaticMethod("GetFiles", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str),
                new FnParameter("searchPattern", BasicTypes.Str, new ScriptValue("*")),
                new FnParameter("allDirectories", BasicTypes.Bool, new ScriptValue(false))
            }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                string searchPattern = ScriptStr.AsCSharp(args[1].TryObject);
                SearchOption option = ScriptBool.AsCSharp(args[2].TryObject) ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                return new ScriptValue(Directory.GetFiles(path, searchPattern, option).Select(f => new ScriptValue(f)).ToList());
            });

            this.AddStaticMethod("GetDirectories", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str),
                new FnParameter("searchPattern", BasicTypes.Str, new ScriptValue("*")),
                new FnParameter("allDirectories", BasicTypes.Bool, new ScriptValue(false))
            }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                string searchPattern = ScriptStr.AsCSharp(args[1].TryObject);
                SearchOption option = ScriptBool.AsCSharp(args[2].TryObject) ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                return new ScriptValue(Directory.GetDirectories(path, searchPattern, option).Select(d => new ScriptValue(d)).ToList());
            });

            this.AddStaticMethod("GetFileSystemEntries", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str),
                new FnParameter("searchPattern", BasicTypes.Str, new ScriptValue("*")),
                new FnParameter("allDirectories", BasicTypes.Bool, new ScriptValue(false))
            }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                string searchPattern = ScriptStr.AsCSharp(args[1].TryObject);
                SearchOption option = ScriptBool.AsCSharp(args[2].TryObject) ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                return new ScriptValue(Directory.GetFileSystemEntries(path, searchPattern, option).Select(e => new ScriptValue(e)).ToList());
            });

            this.AddStaticMethod("EnumerateFiles", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str),
                new FnParameter("searchPattern", BasicTypes.Str, new ScriptValue("*")),
                new FnParameter("allDirectories", BasicTypes.Bool, new ScriptValue(false))
            }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                string searchPattern = ScriptStr.AsCSharp(args[1].TryObject);
                SearchOption option = ScriptBool.AsCSharp(args[2].TryObject) ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                return new ScriptValue(BasicTypes.Iterable.Create(Directory.EnumerateFiles(path, searchPattern, option).Select(f => new ScriptValue(f))));
            });

            this.AddStaticMethod("EnumerateDirectories", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str),
                new FnParameter("searchPattern", BasicTypes.Str, new ScriptValue("*")),
                new FnParameter("allDirectories", BasicTypes.Bool, new ScriptValue(false))
            }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                string searchPattern = ScriptStr.AsCSharp(args[1].TryObject);
                SearchOption option = ScriptBool.AsCSharp(args[2].TryObject) ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                return new ScriptValue(BasicTypes.Iterable.Create(Directory.EnumerateDirectories(path, searchPattern, option).Select(d => new ScriptValue(d))));
            });

            this.AddStaticMethod("EnumerateFileSystemEntries", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str),
                new FnParameter("searchPattern", BasicTypes.Str, new ScriptValue("*")),
                new FnParameter("allDirectories", BasicTypes.Bool, new ScriptValue(false))
            }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                string searchPattern = ScriptStr.AsCSharp(args[1].TryObject);
                SearchOption option = ScriptBool.AsCSharp(args[2].TryObject) ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                return new ScriptValue(BasicTypes.Iterable.Create(Directory.EnumerateFileSystemEntries(path, searchPattern, option).Select(e => new ScriptValue(e))));
            });

            this.AddStaticMethod("GetCurrentDirectory", args => new ScriptValue(Directory.GetCurrentDirectory()));

            this.AddStaticMethod("SetCurrentDirectory", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str)
            }, args =>
            {
                Directory.SetCurrentDirectory(ScriptStr.AsCSharp(args[0].TryObject));
                return ScriptValue.Null;
            });

            this.AddStaticMethod("GetDirectoryRoot", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str)
            }, args => new ScriptValue(Directory.GetDirectoryRoot(ScriptStr.AsCSharp(args[0].TryObject))));

            this.AddStaticMethod("GetParent", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str)
            }, args =>
            {
                DirectoryInfo parent = Directory.GetParent(ScriptStr.AsCSharp(args[0].TryObject));
                return parent == null ? ScriptValue.Null : new ScriptValue(parent.FullName);
            });

            this.AddStaticMethod("GetLogicalDrives", args =>
                new ScriptValue(Directory.GetLogicalDrives().Select(d => new ScriptValue(d)).ToList()));

            this.AddStaticMethod("GetCreationTime", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str)
            }, args => new ScriptValue(BasicTypes.DateTime.Create(Directory.GetCreationTime(ScriptStr.AsCSharp(args[0].TryObject)))));

            this.AddStaticMethod("GetCreationTimeUtc", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str)
            }, args => new ScriptValue(BasicTypes.DateTime.Create(Directory.GetCreationTimeUtc(ScriptStr.AsCSharp(args[0].TryObject)))));

            this.AddStaticMethod("GetLastWriteTime", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str)
            }, args => new ScriptValue(BasicTypes.DateTime.Create(Directory.GetLastWriteTime(ScriptStr.AsCSharp(args[0].TryObject)))));

            this.AddStaticMethod("GetLastWriteTimeUtc", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str)
            }, args => new ScriptValue(BasicTypes.DateTime.Create(Directory.GetLastWriteTimeUtc(ScriptStr.AsCSharp(args[0].TryObject)))));

            this.AddStaticMethod("GetLastAccessTime", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str)
            }, args => new ScriptValue(BasicTypes.DateTime.Create(Directory.GetLastAccessTime(ScriptStr.AsCSharp(args[0].TryObject)))));

            this.AddStaticMethod("GetLastAccessTimeUtc", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str)
            }, args => new ScriptValue(BasicTypes.DateTime.Create(Directory.GetLastAccessTimeUtc(ScriptStr.AsCSharp(args[0].TryObject)))));

            this.AddStaticMethod("SetCreationTime", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str),
                new FnParameter("creationTime", BasicTypes.DateTime)
            }, args =>
            {
                Directory.SetCreationTime(ScriptStr.AsCSharp(args[0].TryObject), ScriptDateTime.AsCSharp(args[1].TryObject));
                return ScriptValue.Null;
            });

            this.AddStaticMethod("SetLastWriteTime", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str),
                new FnParameter("lastWriteTime", BasicTypes.DateTime)
            }, args =>
            {
                Directory.SetLastWriteTime(ScriptStr.AsCSharp(args[0].TryObject), ScriptDateTime.AsCSharp(args[1].TryObject));
                return ScriptValue.Null;
            });

            this.AddStaticMethod("SetLastAccessTime", new List<FnParameter>
            {
                new FnParameter("path", BasicTypes.Str),
                new FnParameter("lastAccessTime", BasicTypes.DateTime)
            }, args =>
            {
                Directory.SetLastAccessTime(ScriptStr.AsCSharp(args[0].TryObject), ScriptDateTime.AsCSharp(args[1].TryObject));
                return ScriptValue.Null;
            });
        }
    }
}
