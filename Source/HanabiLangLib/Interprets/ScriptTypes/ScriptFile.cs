using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptFile : ScriptClass
    {
        private static byte[] ToByteArray(ScriptObject listObj)
        {
            if (listObj == null || !ScriptIterable.TryGetIterable(listObj, out var iter))
                throw new Exceptions.ScriptTypeMismatchException("Expected Iterable of byte values");
            var bytes = new List<byte>();
            foreach (var item in iter)
            {
                var obj = item.TryObject;
                if (obj == null || obj.ClassType != BasicTypes.Int)
                    throw new Exceptions.ScriptTypeMismatchException("Byte list must contain int values");
                bytes.Add(ScriptInt.ValidateToInt8(ScriptInt.AsCSharp(obj)));
            }
            return bytes.ToArray();
        }

        private static string[] ToStringArray(ScriptObject listObj)
        {
            if (listObj == null || !ScriptIterable.TryGetIterable(listObj, out var iter))
                throw new Exceptions.ScriptTypeMismatchException("Expected Iterable of strings");
            var lines = new List<string>();
            foreach (var item in iter)
                lines.Add(item.ToString());
            return lines.ToArray();
        }

        public ScriptFile() : base("File", isStatic: true)
        {
            // Sync methods
            this.AddStaticMethod("ReadAllText", new Func<string, string>(p => File.ReadAllText(p, Encoding.UTF8)))
                .AddStaticMethod("WriteAllText", new Action<string, string>((p, c) => File.WriteAllText(p, c, Encoding.UTF8)))
                .AddStaticMethod("AppendAllText", new Action<string, string>((p, c) => File.AppendAllText(p, c, Encoding.UTF8)))
                .AddStaticMethod("ReadAllLines", new List<FnParameter> { new FnParameter("path", BasicTypes.Str) }, args =>
                {
                    string path = ScriptStr.AsCSharp(args[0].TryObject);
                    return new ScriptValue(File.ReadAllLines(path, Encoding.UTF8).Select(l => new ScriptValue(l)).ToList());
                })
                .AddStaticMethod("WriteAllLines", new List<FnParameter> { new FnParameter("path", BasicTypes.Str), new FnParameter("lines", BasicTypes.Iterable) }, args =>
                {
                    string path = ScriptStr.AsCSharp(args[0].TryObject);
                    File.WriteAllLines(path, ToStringArray(args[1].TryObject), Encoding.UTF8);
                    return ScriptValue.Null;
                })
                .AddStaticMethod("ReadAllBytes", new List<FnParameter> { new FnParameter("path", BasicTypes.Str) }, args =>
                {
                    string path = ScriptStr.AsCSharp(args[0].TryObject);
                    return new ScriptValue(File.ReadAllBytes(path).Select(b => new ScriptValue((long)b)).ToList());
                })
                .AddStaticMethod("WriteAllBytes", new List<FnParameter> { new FnParameter("path", BasicTypes.Str), new FnParameter("bytes", BasicTypes.Iterable) }, args =>
                {
                    string path = ScriptStr.AsCSharp(args[0].TryObject);
                    File.WriteAllBytes(path, ToByteArray(args[1].TryObject));
                    return ScriptValue.Null;
                })
                .AddStaticMethod("Exists", new Func<string, bool>(File.Exists))
                .AddStaticMethod("Delete", new Action<string>(File.Delete))
                .AddStaticMethod("Copy", new List<FnParameter>
                {
                    new FnParameter("sourceFileName", BasicTypes.Str),
                    new FnParameter("destFileName", BasicTypes.Str),
                    new FnParameter("overwrite", BasicTypes.Bool, new ScriptValue(false))
                }, args =>
                {
                    File.Copy(ScriptStr.AsCSharp(args[0].TryObject), ScriptStr.AsCSharp(args[1].TryObject), ScriptBool.AsCSharp(args[2].TryObject));
                    return ScriptValue.Null;
                })
                .AddStaticMethod("Move", new Action<string, string>(File.Move))
                .AddStaticMethod("CreateDirectory", new List<FnParameter> { new FnParameter("path", BasicTypes.Str) }, args =>
                {
                    Directory.CreateDirectory(ScriptStr.AsCSharp(args[0].TryObject));
                    return ScriptValue.Null;
                })
                .AddStaticMethod("DirectoryExists", new Func<string, bool>(Directory.Exists))
                .AddStaticMethod("DeleteDirectory", new List<FnParameter>
                {
                    new FnParameter("path", BasicTypes.Str),
                    new FnParameter("recursive", BasicTypes.Bool, new ScriptValue(false))
                }, args =>
                {
                    Directory.Delete(ScriptStr.AsCSharp(args[0].TryObject), ScriptBool.AsCSharp(args[1].TryObject));
                    return ScriptValue.Null;
                })
                .AddStaticMethod("GetFiles", new List<FnParameter> { new FnParameter("path", BasicTypes.Str) }, args =>
                {
                    return new ScriptValue(Directory.GetFiles(ScriptStr.AsCSharp(args[0].TryObject)).Select(f => new ScriptValue(f)).ToList());
                })
                .AddStaticMethod("GetDirectories", new List<FnParameter> { new FnParameter("path", BasicTypes.Str) }, args =>
                {
                    return new ScriptValue(Directory.GetDirectories(ScriptStr.AsCSharp(args[0].TryObject)).Select(d => new ScriptValue(d)).ToList());
                });

            // Async methods (returning Task)
            this.AddStaticMethod("ReadAllTextAsync", new List<FnParameter> { new FnParameter("path", BasicTypes.Str) }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                Task<ScriptValue> task = Task.Run(() => new ScriptValue(File.ReadAllText(path, Encoding.UTF8)));
                return new ScriptValue(BasicTypes.Task.Create(task));
            })
            .AddStaticMethod("WriteAllTextAsync", new List<FnParameter> { new FnParameter("path", BasicTypes.Str), new FnParameter("contents", BasicTypes.Str) }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                string contents = ScriptStr.AsCSharp(args[1].TryObject);
                Task<ScriptValue> task = Task.Run(() => { File.WriteAllText(path, contents, Encoding.UTF8); return ScriptValue.Null; });
                return new ScriptValue(BasicTypes.Task.Create(task));
            })
            .AddStaticMethod("AppendAllTextAsync", new List<FnParameter> { new FnParameter("path", BasicTypes.Str), new FnParameter("contents", BasicTypes.Str) }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                string contents = ScriptStr.AsCSharp(args[1].TryObject);
                Task<ScriptValue> task = Task.Run(() => { File.AppendAllText(path, contents, Encoding.UTF8); return ScriptValue.Null; });
                return new ScriptValue(BasicTypes.Task.Create(task));
            })
            .AddStaticMethod("ReadAllLinesAsync", new List<FnParameter> { new FnParameter("path", BasicTypes.Str) }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                Task<ScriptValue> task = Task.Run(() => new ScriptValue(File.ReadAllLines(path, Encoding.UTF8).Select(l => new ScriptValue(l)).ToList()));
                return new ScriptValue(BasicTypes.Task.Create(task));
            })
            .AddStaticMethod("WriteAllLinesAsync", new List<FnParameter> { new FnParameter("path", BasicTypes.Str), new FnParameter("lines", BasicTypes.Iterable) }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                string[] lines = ToStringArray(args[1].TryObject);
                Task<ScriptValue> task = Task.Run(() => { File.WriteAllLines(path, lines, Encoding.UTF8); return ScriptValue.Null; });
                return new ScriptValue(BasicTypes.Task.Create(task));
            })
            .AddStaticMethod("ReadAllBytesAsync", new List<FnParameter> { new FnParameter("path", BasicTypes.Str) }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                Task<ScriptValue> task = Task.Run(() => new ScriptValue(File.ReadAllBytes(path).Select(b => new ScriptValue((long)b)).ToList()));
                return new ScriptValue(BasicTypes.Task.Create(task));
            })
            .AddStaticMethod("WriteAllBytesAsync", new List<FnParameter> { new FnParameter("path", BasicTypes.Str), new FnParameter("bytes", BasicTypes.Iterable) }, args =>
            {
                string path = ScriptStr.AsCSharp(args[0].TryObject);
                byte[] bytes = ToByteArray(args[1].TryObject);
                Task<ScriptValue> task = Task.Run(() => { File.WriteAllBytes(path, bytes); return ScriptValue.Null; });
                return new ScriptValue(BasicTypes.Task.Create(task));
            });
        }
    }
}
