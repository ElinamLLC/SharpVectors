using System;
using System.Xml;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;

using SharpVectors.Dom;
using SharpVectors.Dom.Svg;

namespace SharpVectors.Renderers.Gdi
{
    public sealed class GdiRenderingHelper
    {
        #region Private Fields

        private string _currentLang;
        private string _currentLangName;

        private GdiGraphicsRenderer _renderer;

        //private Dictionary<ISvgElement, GdiRenderingBase> _rendererMap;
        //        private Stack<GdiRenderingBase> _rendererMap;
        private IDictionary<string, GdiRenderingBase> _rendererMap;

        // A simple way to prevent use element circular references.
        private ISet<string> _useIdElements;
        private ISet<int> _useElements;

        #endregion

        #region Constructors and Destructor

        public GdiRenderingHelper(GdiGraphicsRenderer renderer)
        {
            var cultureInfo = CultureInfo.CurrentCulture;

            _currentLang     = cultureInfo.TwoLetterISOLanguageName;
            _currentLangName = cultureInfo.Name;
            _renderer        = renderer;
            //_rendererMap = new Dictionary<ISvgElement, GdiRenderingBase>();
//            _rendererMap = new Stack<GdiRenderingBase>();
            _rendererMap = new Dictionary<string, GdiRenderingBase>(StringComparer.OrdinalIgnoreCase);

            _useElements = new HashSet<int>();
            _useIdElements = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        #endregion

        #region Public Methods

        public void Render(ISvgDocument docElement)
        {
            SvgSvgElement root = docElement.RootElement as SvgSvgElement;

            if (root != null)
            {
                this.Render(root);
            }
        }

        public void Render(SvgDocument docElement)
        {
            SvgSvgElement root = docElement.RootElement as SvgSvgElement;

            if (root != null)
            {
                this.Render(root);
            }
        }

        public void Render(ISvgElement svgElement)
        {
            if (svgElement == null)
            {
                return;
            }
            
            string elementName = svgElement.LocalName;

            if (string.Equals(elementName, "use"))
            {
                RenderUseElement(svgElement);
            }
            else
            {
                RenderElement(svgElement);
            }
        }

        public void RenderChildren(ISvgElement svgElement)
        {
            if (svgElement == null)
            {
                return;
            }

            string elementName = svgElement.LocalName;

            if (string.Equals(elementName, "switch"))
            {
                RenderSwitchChildren(svgElement);
            }
            else
            {
                RenderElementChildren(svgElement);
            }
        }

        #endregion

        #region Private Methods

        private bool BeginUseElement(SvgUseElement element, out int hashCode)
        {
            hashCode = -1;

            if (element.Href != null && !string.IsNullOrWhiteSpace(element.Href.AnimVal))
            {
                var hrefVal = element.Href.AnimVal;
                int hashStart = hrefVal.IndexOf("#", StringComparison.OrdinalIgnoreCase);
                if (hashStart > -1)
                {
                    var svgRoot = element.OwnerSvgElement;
                    var elemId = hrefVal.Substring(hashStart + 1).Trim();
                    if (!string.IsNullOrWhiteSpace(elemId)
                        && elemId.Equals(svgRoot.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }
            }

            string useId = element.Id;
            if (string.IsNullOrWhiteSpace(useId))
            {
                hashCode = element.OuterXml.GetHashCode();
                if (_useElements.Contains(hashCode))
                {
                    return false;
                }

                _useElements.Add(hashCode);
            }
            else
            {
                if (_useIdElements.Contains(useId))
                {
                    return false;
                }
                _useIdElements.Add(useId);
            }

            return true;
        }

        private bool EndUseElement(SvgUseElement element, int hashCode)
        {
            bool isRemoved = _useElements.Remove(hashCode);
            string useId = element.Id;
            if (string.IsNullOrWhiteSpace(useId))
            {
                //int hashCode = element.OuterXml.GetHashCode();

                return isRemoved;
            }
            return _useIdElements.Remove(useId);
        }

        private void RenderElement(ISvgElement svgElement)
        {
            bool isNotRenderable = !svgElement.IsRenderable || string.Equals(svgElement.LocalName, "a");

            if (isNotRenderable)
            {
                return;
            }
            SvgElement currentElement = (SvgElement)svgElement;

            GdiRenderingBase renderingNode = GdiRendering.Create(currentElement);
            if (renderingNode == null)
            {
                return;
            }

            if (!renderingNode.NeedRender(_renderer))
            {
                renderingNode.Dispose();
                renderingNode = null;
                return;
            }
            var comparer = StringComparison.OrdinalIgnoreCase;

            bool shouldRender = true;
            SvgStyleableElement stylable = svgElement as SvgStyleableElement;
            if (stylable != null)
            {
                string sVisibility = stylable.GetPropertyValue(CssConstants.PropVisibility);
                string sDisplay    = stylable.GetPropertyValue(CssConstants.PropDisplay);
                if (string.Equals(sVisibility, CssConstants.ValHidden, comparer) 
                    || string.Equals(sDisplay, CssConstants.ValNone, comparer))
                {
                    shouldRender = false;
                }
            }

            if (shouldRender) 
            {
                //_rendererMap[svgElement] = renderingNode;
                //                _rendererMap.Push(renderingNode);

                if (_rendererMap.ContainsKey(currentElement.UniqueId))
                {
                    // Might be circular rendering...
                    //                System.Diagnostics.Debug.WriteLine("Circular Object: " + currentElement.LocalName);
                    return;
                }

                _rendererMap[currentElement.UniqueId] = renderingNode;
                renderingNode.BeforeRender(_renderer);

                renderingNode.Render(_renderer);

                if (!renderingNode.IsRecursive && svgElement.HasChildNodes)
                {
                    RenderChildren(svgElement);
                }

                //renderingNode = _rendererMap[svgElement];
                renderingNode = _rendererMap[currentElement.UniqueId];
//                renderingNode = _rendererMap.Pop();
                Debug.Assert(renderingNode.Element == svgElement);
                renderingNode.AfterRender(_renderer);

                _rendererMap.Remove(currentElement.UniqueId);

                //_rendererMap.Remove(svgElement);
            }

            renderingNode.Dispose();
            renderingNode = null;
        }

        private void RenderElementAs(SvgElement svgElement)
        {
            GdiRenderingBase renderingNode = GdiRendering.Create(svgElement);
            if (renderingNode == null)
            {
                return;
            }

            if (!renderingNode.NeedRender(_renderer))
            {
                //renderingNode.Dispose();
                //renderingNode = null;
                return;
            }

            _rendererMap[svgElement.UniqueId] = renderingNode;
            renderingNode.BeforeRender(_renderer);

            renderingNode.Render(_renderer);

            if (!renderingNode.IsRecursive && svgElement.HasChildNodes)
            {
                RenderChildren(svgElement);
            }

            renderingNode = _rendererMap[svgElement.UniqueId];
            renderingNode.AfterRender(_renderer);

            _rendererMap.Remove(svgElement.UniqueId);

            //renderingNode.Dispose();
            //renderingNode = null;
        }

        private void RenderUseElement(ISvgElement svgElement)
        {
            SvgUseElement useElement = (SvgUseElement)svgElement;

            int hashCode = 0; // useElement.OuterXml.GetHashCode();

            if (!this.BeginUseElement(useElement, out hashCode))
            {
                return;
            }

            SvgDocument document = useElement.OwnerDocument;

            XmlElement refEl = useElement.ReferencedElement;
            if (refEl == null)
            {
                this.EndUseElement(useElement, hashCode);
                return;
            }
            XmlElement sourceRefEl = refEl;
            XmlElement refElParent = refEl.ParentNode as XmlElement;
            var siblingNode = refEl.PreviousSibling;
            if (siblingNode != null && siblingNode.NodeType == XmlNodeType.Whitespace)
            {
                siblingNode = siblingNode.PreviousSibling;
            }

            // For the external node, the documents are different, and we may not be
            // able to insert this node, so we first import it...
            if (useElement.OwnerDocument != refEl.OwnerDocument)
            {
                var importedNode = useElement.OwnerDocument.ImportNode(refEl, true) as XmlElement;

                if (importedNode != null)
                {
                    MarkImportedTree(importedNode, sourceRefEl, refEl.OwnerDocument as SvgDocument);
                    refEl = importedNode;
                }
            }
            else
            {
                // For elements/nodes within the same document, clone it.
                refEl = (XmlElement)refEl.CloneNode(true);

                MarkImportedTree(refEl, sourceRefEl, sourceRefEl.OwnerDocument as SvgDocument);
            }
            // Reset any ID on the cloned/copied element to avoid duplication of IDs.
            //           refEl.SetAttribute("id", "");

            useElement.OwnerDocument.Static = true;
            useElement.CopyToReferencedElement(refEl);

            XmlElement refSiblingEl = null;
            string useId = null;

            // Compensate for the parent's class and sibling css loss from cloning...
            if (refElParent != null && refElParent.HasAttribute("class"))
            {
                var parentClass = refElParent.GetAttribute("class");
                if (!string.IsNullOrWhiteSpace(parentClass))
                {
                    var parentEl = document.CreateElement(refElParent.LocalName);
                    parentEl.SetAttribute("class", parentClass);

                    parentEl.AppendChild(refEl);

                    refEl = parentEl;
                }
            }
            else if (refElParent != null && siblingNode != null)
            {
                var siblingEl = siblingNode as XmlElement;
                if (siblingEl != null && siblingEl.HasAttribute("class"))
                {
                    var siblingClass = siblingEl.GetAttribute("class");
                    if (!string.IsNullOrWhiteSpace(siblingClass))
                    {
                        refSiblingEl = (XmlElement)siblingEl.CloneNode(true);

                        useElement.AppendChild(refSiblingEl);
                    }
                }
            }
            else
            {
                //useId = useElement.Id;
                //useElement.SetAttribute("id", "");
            }

            useElement.AppendChild(refEl);

            // Now, render the use element...
            this.RenderElement(svgElement);

            if (refSiblingEl != null)
            {
                useElement.RemoveChild(refSiblingEl);
            }
            useElement.RemoveChild(refEl);
            useElement.RestoreReferencedElement(refEl);

            if (useId != null)
            {
                useElement.SetAttribute("id", useId);
            }

            this.EndUseElement(useElement, hashCode);
        }

        private static void MarkImportedTree(XmlElement clonedElement, XmlElement sourceElement, SvgDocument sourceDocument)
        {
            if (clonedElement == null || sourceElement == null || sourceDocument == null)
            {
                return;
            }

            SvgElement clonedSvgElement = clonedElement as SvgElement;
            SvgElement sourceSvgElement = sourceElement as SvgElement;

            if (clonedSvgElement != null && sourceSvgElement != null)
            {
                clonedSvgElement.Imported = true;
                clonedSvgElement.ImportNode = sourceSvgElement;
                clonedSvgElement.ImportDocument = sourceDocument;
            }

            int childCount = Math.Min(clonedElement.ChildNodes.Count, sourceElement.ChildNodes.Count);
            for (int i = 0; i < childCount; i++)
            {
                XmlElement clonedChild = clonedElement.ChildNodes[i] as XmlElement;
                XmlElement sourceChild = sourceElement.ChildNodes[i] as XmlElement;

                if (clonedChild != null && sourceChild != null)
                {
                    MarkImportedTree(clonedChild, sourceChild, sourceDocument);
                }
            }
        }

        private void RenderElementChildren(ISvgElement svgElement)
        {
            foreach (XmlNode node in svgElement.ChildNodes)
            {
                if (node.NodeType != XmlNodeType.Element)
                {
                    continue;
                }

                SvgElement element = node as SvgElement;
                if (element != null)
                {
                    this.Render(element);
                }
            }
        }

        private void RenderSwitchChildren(ISvgElement svgElement)
        {
            // search through all child elements and find one that passes all tests
            foreach (XmlNode node in svgElement.ChildNodes)
            {
                if (node.NodeType != XmlNodeType.Element)
                {
                    continue;
                }

                SvgElement element = node as SvgElement;
                ISvgTests testsElement = node as ISvgTests;
                if (element != null && testsElement != null && PassesSwitchAllTest(testsElement))
                {
                    this.Render(element);

                    // make sure we only render the first element that passes
                    break;
                }
            }
        }

        private bool PassesSwitchAllTest(ISvgTests element)
        {
            SvgDocument ownerDocument = ((SvgElement)element).OwnerDocument;

            bool requiredFeatures = true;
            if (element.RequiredFeatures.NumberOfItems > 0)
            {
                foreach (string req in element.RequiredFeatures)
                {
                    if (!ownerDocument.Supports(req, string.Empty))
                    {
                        requiredFeatures = false;
                        break;
                    }
                }
            }
            if (!requiredFeatures)
            {
                return false;
            }

            bool requiredExtensions = true;
            if (element.RequiredExtensions.NumberOfItems > 0)
            {
                foreach (string req in element.RequiredExtensions)
                {
                    if (!ownerDocument.Supports(req, string.Empty))
                    {
                        requiredExtensions = false;
                        break;
                    }
                }
            }
            if (!requiredExtensions)
            {
                return false;
            }

            bool systemLanguage = true;
            if (element.SystemLanguage.NumberOfItems > 0)
            {
                systemLanguage = false;
                // TODO: or if one of the languages indicated by user preferences exactly 
                // equals a prefix of one of the languages given in the value of this 
                // parameter such that the first tag character following the prefix is "-".

                foreach (string req in element.SystemLanguage)
                {
                    if (string.Equals(req, _currentLang, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(req, _currentLangName, StringComparison.OrdinalIgnoreCase))
                    {
                        systemLanguage = true;
                    }
                }
            }

            return systemLanguage;
        }

        #endregion
    }
}
