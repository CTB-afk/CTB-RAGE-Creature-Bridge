using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Utilities
{
    public static class PathUtil
    {


        public static string GetCommonFolder(IEnumerable<string> files)
        {
            //find the first parent folder that is common to all the given files
            //returns null if nothing common was found
            if (files == null) return null;
            var path = (string)null;
            var compinf = CultureInfo.InvariantCulture.CompareInfo;
            var dirsep = Path.DirectorySeparatorChar;
            foreach (var file in files)
            {
                var test = file?.Replace('/', dirsep);
                if (string.IsNullOrEmpty(test)) continue;
                var tpath = test;
                if (Path.EndsInDirectorySeparator(test) == false)//could be a folder already
                {
                    tpath = Path.GetDirectoryName(test) + dirsep;//it's a filename, so get the folder
                }
                if (string.IsNullOrEmpty(path))
                {
                    path = tpath;
                    continue;
                }
                var maxlen = Math.Min(path.Length, tpath.Length);
                var matchi = -1;
                for (var i = 0; i < maxlen; i++)
                {
                    var c = compinf.Compare(path, i, 1, tpath, i, 1, CompareOptions.OrdinalIgnoreCase);
                    if (c != 0) break;
                    matchi = i;
                }
                if (matchi < 0)
                {
                    return null;//there's no common path here!
                }
                var newpath = path.Substring(0, matchi + 1);
                if (Path.EndsInDirectorySeparator(newpath) == false)
                {
                    //the matching substring was only part of the folder.. so the common path is the parent here
                    newpath = Path.GetDirectoryName(newpath) + dirsep;
                }
                path = newpath;
            }
            return path;
        }


    }
}
