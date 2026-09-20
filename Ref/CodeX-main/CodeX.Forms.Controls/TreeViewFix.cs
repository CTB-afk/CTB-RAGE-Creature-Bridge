using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CodeX.Forms.Controls
{
    public partial class TreeViewFix : TreeView
    {
        //multi-selectable TreeView - ignore SelectedNode and use SelectedNodes instead (but don't modify the list manually - use SetSelectedNodes!)
        public List<TreeNode> SelectedNodes = new List<TreeNode>();
        private Brush HighlightBrush;
        private Brush BackgroundBrush;

        public TreeViewFix()
        {
            DrawMode = TreeViewDrawMode.OwnerDrawText;
        }

        public void ClearNodes()
        {
            Nodes.Clear();
            SelectedNodes.Clear();
        }

        public void SetSelectedNodes(IEnumerable<TreeNode> nodes)
        {
            //instead of using SelectedItem, this should be used instead to update the selection
            ClearSelectedNodes();
            if (nodes != null)
            {
                SelectedNodes.AddRange(nodes);
                foreach (var node in SelectedNodes)
                {
                    SetNodeHighlighted(node, true);
                }
            }
            OnAfterSelect(new TreeViewEventArgs(null));//just fire the event, don't select/deselect another node
        }

        private void ClearSelectedNodes()
        {
            foreach (var node in SelectedNodes)
            {
                SetNodeHighlighted(node, false);
            }
            SelectedNodes.Clear();
        }

        private void SetNodeHighlighted(TreeNode node, bool highlighted)
        {
            if (node == null) return;
            node.BackColor = highlighted ? SystemColors.Highlight : Color.Empty;
            node.ForeColor = highlighted ? SystemColors.HighlightText : Color.Empty;
        }

        private void SelectOrDeselect(TreeNode n)
        {
            bool focused = true;// ContainsFocus;
            bool addSelection = focused && ((ModifierKeys & Keys.Control) > 0);
            bool fillSelection = focused && ((ModifierKeys & Keys.Shift) > 0);
            if (addSelection)
            {
                if (SelectedNodes.Contains(n))
                {
                    SetNodeHighlighted(n, false);
                    SelectedNodes.Remove(n);
                }
                else
                {
                    SelectedNodes.Add(n);
                }
            }
            else if (fillSelection)
            {
                var snode = (SelectedNodes.Count == 0) ? null : SelectedNodes[SelectedNodes.Count - 1];
                var pnode = snode?.Parent;

                if ((pnode == null) || (pnode != n?.Parent))
                {
                    if (!SelectedNodes.Contains(n)) SelectedNodes.Add(n);
                }
                else
                {
                    bool start = false;
                    ClearSelectedNodes();
                    foreach (TreeNode cnode in pnode.Nodes)
                    {
                        if (start)
                        {
                            SelectedNodes.Add(cnode);
                        }
                        if (cnode == snode)
                        {
                            if (start) break;
                            else start = true;
                            SelectedNodes.Add(cnode);
                        }
                        if (cnode == n)
                        {
                            if (start) break;
                            else start = true;
                            SelectedNodes.Add(cnode);
                        }
                    }
                }
            }
            else
            {
                ClearSelectedNodes();
                SelectedNodes.Add(n);
            }
            if (SelectedNodes.Count > 0)
            {
                var selnode = SelectedNode;
                var selfound = false;
                foreach (var node in SelectedNodes)
                {
                    SetNodeHighlighted(node, true);
                    if (node == selnode) selfound = true;
                }
                if (selfound == false)
                {
                    SetNodeHighlighted(selnode, false);
                }
            }

        }

        protected override void OnDrawNode(DrawTreeNodeEventArgs e)
        {
            if (HighlightBrush == null) HighlightBrush = new SolidBrush(SystemColors.Highlight);
            if (BackgroundBrush == null) BackgroundBrush = new SolidBrush(BackColor);

            var selected = (e.Node.BackColor != Color.Empty);//this is a bit hacky, but works due to SetNodeHighlighted
            var textcol = (selected ? e.Node.ForeColor : ForeColor);
            var brush = (selected ? HighlightBrush : BackgroundBrush);
            var box = e.Node.Bounds;
            if (e.Node.IsSelected)//this is really the last clicked node
            {
                e.Graphics.FillRectangle(brush, box);//allow the default highlighting to be hidden, since this node might not be in selected list
                e.Graphics.DrawRectangle(SystemPens.Highlight, new Rectangle(box.X, box.Y, box.Width, box.Height - 1));//possibly this box includes border which gets drawn over by the next item
            }
            else if (selected)
            {
                e.Graphics.FillRectangle(brush, box);
            }

            TextRenderer.DrawText(e.Graphics, e.Node.Text, e.Node.TreeView.Font, box, textcol);
        }

        protected override void OnAfterSelect(TreeViewEventArgs e)
        {
            if (e.Node != null)
            {
                SelectOrDeselect(e.Node);
            }
            base.OnAfterSelect(e);
        }

        protected override void OnNodeMouseClick(TreeNodeMouseClickEventArgs e)
        {
            if (e.Node == SelectedNode)
            {
                OnAfterSelect(new TreeViewEventArgs(e.Node));//this won't be raised otherwise, since we're just clicking the currently selected node
            }
            base.OnNodeMouseClick(e);
        }

    }
}
