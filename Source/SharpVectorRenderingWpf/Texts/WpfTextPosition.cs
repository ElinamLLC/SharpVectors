using System;

using System.Windows;

namespace SharpVectors.Renderers.Texts
{
    public struct WpfTextPosition
    {
        private Point  _location;
        private Point _delta;
        private double _rotation;
        private bool _hasX;
        private bool _hasY;
        private bool _hasDx;
        private bool _hasDy;
        private bool _hasRotation;
        
        public WpfTextPosition(Point location, Point delta, double rotation, bool hasX,
            bool hasY, bool hasDx, bool hasDy, bool hasRotation)
        {
            if (Double.IsNaN(rotation) || Double.IsInfinity(rotation))
            {
                rotation = 0;
            }
            _location = location;
            _delta = delta;
            _rotation = rotation;
            _hasX = hasX;
            _hasY = hasY;
            _hasDx = hasDx;
            _hasDy = hasDy;
            _hasRotation = hasRotation;
        }

        public Point Location
        {
            get 
            { 
                return _location; 
            }
            set 
            { 
                _location = value; 
            }
        }

        public void ApplyTo(ref Point location, ref float rotation)
        {
            if (_hasX)
            {
                location.X = _location.X;
            }
            if (_hasY)
            {
                location.Y = _location.Y;
            }
            if (_hasDx)
            {
                location.X += _delta.X;
            }
            if (_hasDy)
            {
                location.Y += _delta.Y;
            }
            if (_hasRotation)
            {
                rotation = (float)_rotation;
            }
        }

        public double Rotation
        {
            get 
            { 
                return _rotation; 
            }
            set 
            {
                if (Double.IsNaN(value) || Double.IsInfinity(value))
                {
                    _rotation = 0; 
                }
                else
                {
                    _rotation = value; 
                }
            }
        }

        public bool HasRotation
        {
            get { return _hasRotation; }
        }

        public bool HasCoordinates
        {
            get { return _hasX || _hasY || _hasDx || _hasDy; }
        }

        public bool HasX
        {
            get { return _hasX; }
        }

        public bool HasY
        {
            get { return _hasY; }
        }

        public WpfTextPosition WithRotation(double rotation)
        {
            return new WpfTextPosition(_location, _delta, rotation, _hasX, _hasY,
                _hasDx, _hasDy, true);
        }
    }
}
