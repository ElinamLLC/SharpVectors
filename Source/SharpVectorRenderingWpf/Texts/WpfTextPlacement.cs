using System;
using System.Collections.Generic;

using System.Windows;

using SharpVectors.Dom.Svg;

namespace SharpVectors.Renderers.Texts
{
    public sealed class WpfTextPlacement
    {
        #region Private Fields

        private bool _isRotateOnly;
        private Point _location;
        private double _rotation;
        private IList<WpfTextPosition> _positions;

        #endregion

        #region Constructors and Destructor

        public WpfTextPlacement()
        {
        }

        public WpfTextPlacement(Point location, double rotation)
        {
            if (double.IsNaN(rotation) || double.IsInfinity(rotation))
            {
                rotation = 0;
            }

            _location = location;
            _rotation = rotation;
        }

        public WpfTextPlacement(Point location, double rotation,
            IList<WpfTextPosition> positions, bool isRotateOnly)
        {
            if (double.IsNaN(rotation) || double.IsInfinity(rotation))
            {
                rotation = 0;
            }

            _location = location;
            _rotation = rotation;
            _positions = positions;
            _isRotateOnly = isRotateOnly;
        }

        #endregion

        #region Public Properties

        public bool HasPositions
        {
            get {
                return (_positions != null && _positions.Count != 0);
            }
        }

        public bool HasOnlyInitialCoordinates
        {
            get {
                if (_positions == null || _positions.Count == 0 || !_positions[0].HasCoordinates)
                {
                    return false;
                }

                for (int i = 1; i < _positions.Count; i++)
                {
                    if (_positions[i].HasCoordinates)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public Point Location
        {
            get {
                return _location;
            }
        }

        public double Rotation
        {
            get {
                return _rotation;
            }
        }

        public bool IsRotateOnly
        {
            get {
                return _isRotateOnly;
            }
        }

        public IList<WpfTextPosition> Positions
        {
            get {
                return _positions;
            }
        }

        #endregion

        #region Public Methods

        public static WpfTextPlacement Create(SvgTextPositioningElement posElement, Point p, bool isTextPath = false)
        {
            ISvgLengthList xValues  = posElement.X.AnimVal;
            ISvgLengthList yValues  = posElement.Y.AnimVal;
            ISvgLengthList dxValues = posElement.Dx.AnimVal;
            ISvgLengthList dyValues = posElement.Dy.AnimVal;
            ISvgNumberList rValues  = posElement.Rotate.AnimVal;

            uint xCount = isTextPath ? 0 : xValues.NumberOfItems;
            uint yCount = yValues.NumberOfItems;
            uint dxCount = isTextPath ? 0 : dxValues.NumberOfItems;
            uint dyCount = dyValues.NumberOfItems;
            uint rCount = rValues.NumberOfItems;

            double xValue = p.X;
            double yValue = p.Y;
            double rValue  = 0;
            double dxValue = 0;
            double dyValue = 0;

            if (xCount > 0)
            {
                xValue = xValues.GetItem(xCount - 1).Value;
            }
            if (yCount > 0)
            {
                yValue = yValues.GetItem(yCount - 1).Value;
            }
            if (dxCount > 0)
            {
                dxValue = dxValues.GetItem(dxCount - 1).Value;
            }
            if (dyCount > 0)
            {
                dyValue = dyValues.GetItem(dyCount - 1).Value;
            }
            if (rCount > 0)
            {
                // If the element contains more characters than the number of values specified 
                // in the "rotate" attribute. In this case the last value specified in the "rotate" 
                // attribute of the "tspan" must be applied to the remaining characters in the string.
                rValue = rValues.GetItem(rCount - 1).Value;
            }

            bool requiresGlyphPositioning = xCount > 1 || yCount > 1 || dxCount > 1 || dyCount > 1 || rCount > 0;
            if (requiresGlyphPositioning)
            {
                uint itemCount = Math.Max(Math.Max(xCount, yCount), Math.Max(dxCount, dyCount));
                itemCount = Math.Max(itemCount, rCount);
                var textPositions = new List<WpfTextPosition>((int)itemCount);
                bool isRotateOnly = xCount == 0 && yCount == 0 && dxCount == 0 && dyCount == 0;

                for (uint i = 0; i < itemCount; i++)
                {
                    bool hasX = i < xCount;
                    bool hasY = i < yCount;
                    bool hasDx = i < dxCount;
                    bool hasDy = i < dyCount;
                    bool hasRotation = rCount > 0;
                    double xNext = hasX ? xValues.GetItem(i).Value : 0;
                    double yNext = hasY ? yValues.GetItem(i).Value : 0;
                    double dxNext = hasDx ? dxValues.GetItem(i).Value : 0;
                    double dyNext = hasDy ? dyValues.GetItem(i).Value : 0;
                    double rNext = i < rCount ? rValues.GetItem(i).Value : rValue;

                    textPositions.Add(new WpfTextPosition(new Point(xNext, yNext),
                        new Point(dxNext, dyNext), rNext, hasX, hasY, hasDx, hasDy, hasRotation));
                }

                return new WpfTextPlacement(p, rValue, textPositions, isRotateOnly);
            }

            if (xCount > 0)
            {
                p.X = xValue;
            }
            if (yCount > 0)
            {
                p.Y = yValue;
            }
            p.X += dxValue;
            p.Y += dyValue;

            return new WpfTextPlacement(p, rValue);
        }

        public void UpdatePositions(string targetText)
        {
            if (string.IsNullOrEmpty(targetText) || _positions == null || _positions.Count == 0 ||
                !_positions[_positions.Count - 1].HasRotation)
            {
                return;
            }

            while (_positions.Count < targetText.Length)
            {
                _positions.Add(new WpfTextPosition(new Point(), new Point(), _rotation,
                    false, false, false, false, true));
            }
        }

        #endregion
    }
}
