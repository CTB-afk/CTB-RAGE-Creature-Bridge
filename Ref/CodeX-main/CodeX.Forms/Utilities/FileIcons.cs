using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms.Utilities
{
    public partial class FileIcons : Component
    {
        public FileIcons()
        {
            InitializeComponent();
        }

        public FileIcons(IContainer container)
        {
            container.Add(this);

            InitializeComponent();
        }

        public ImageList Icons => FileImageList16;
    }
}
