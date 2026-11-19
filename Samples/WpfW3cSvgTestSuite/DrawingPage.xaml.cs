using System;
using System.IO;
using System.Diagnostics;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WpfW3cSvgTestSuite
{
    /// <summary>
    /// Interaction logic for DrawingPage.xaml
    /// </summary>
    public partial class DrawingPage : Page, ITestPage
    {
        #region Public Fields

        public const int ImageWidth  = 480;
        public const int ImageHeight = 360;

        #endregion

        #region Private Fields

        private int _viewBoxWidth;
        private int _viewBoxHeight;

        #endregion

        #region Constructors and Destructor

        public DrawingPage()
        {
            InitializeComponent();

            _viewBoxWidth        = 0;
            _viewBoxHeight       = 0;
            //_wpfSettings         = new WpfDrawingSettings();

            //_fileReader          = new FileSvgReader(_wpfSettings);
            //_fileReader.SaveXaml = false;
            //_fileReader.SaveZaml = false;

            this.Loaded      += OnPageLoaded;
            this.SizeChanged += OnPageSizeChanged;
        }

        #endregion

        #region Public Properties

        #endregion

        #region Public Methods

        public bool LoadDocument(string pngFilePath)
        {
            if (string.IsNullOrWhiteSpace(pngFilePath) || !File.Exists(pngFilePath))
            {
                return false;
            }
            BitmapSource bitmap = null;
            try
            {
                bitmap = new BitmapImage(new Uri(pngFilePath));
                if (bitmap.DpiY < 96) // Some of the images were not created in right DPI
                {
                    double dpi = 96;
                    int width  = bitmap.PixelWidth;
                    int height = bitmap.PixelHeight;

                    int stride       = width * 4; // 4 bytes per pixel
                    byte[] pixelData = new byte[stride * height];
                    bitmap.CopyPixels(pixelData, stride, 0);

                    bitmap = BitmapSource.Create(width, height, dpi, dpi, PixelFormats.Bgra32, null, pixelData, stride);
                }

                pngResult.Source = bitmap;

                pngCanvas.Width  = bitmap.Width + 10;
                pngCanvas.Height = bitmap.Height + 10;

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.ToString());

                return false;
            }
        }

        public bool LoadDocument(string pngFilePath, SvgTestInfo testInfo, object extraInfo)
        {
            this.UnloadDocument();

            if (extraInfo == null)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(pngFilePath))
            {
                return false;
            }
            DrawingGroup drawing = extraInfo as DrawingGroup;
            if (drawing == null)
            {
                return false;
            }

            BitmapSource bitmap = null;
            try
            {
                bitmap = new BitmapImage(new Uri(pngFilePath));
                if (bitmap.DpiY < 96) // Some of the images were not created in right DPI
                {
                    double dpi = 96;
                    int width  = bitmap.PixelWidth;
                    int height = bitmap.PixelHeight;

                    int stride = width * 4; // 4 bytes per pixel
                    byte[] pixelData = new byte[stride * height];
                    bitmap.CopyPixels(pixelData, stride, 0);

                    bitmap = BitmapSource.Create(width, height, dpi, dpi, 
                        PixelFormats.Bgra32, null, pixelData, stride);
                }

                pngResult.Source = bitmap;

                pngCanvas.Width  = bitmap.Width + 10;
                pngCanvas.Height = bitmap.Height + 10;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.ToString());
            }

            try
            {
                Rect drawingBounds = drawing.Bounds;

                Drawing visualDrawing = drawing;
                if (!drawingBounds.IsEmpty && (!drawingBounds.X.Equals(0) || !drawingBounds.Y.Equals(0)))
                {
                    DrawingGroup normalizedDrawing = new DrawingGroup();
                    normalizedDrawing.Children.Add(drawing);
                    normalizedDrawing.Transform = new TranslateTransform(-drawingBounds.X, -drawingBounds.Y);

                    visualDrawing = normalizedDrawing;
                }

                if (_viewBoxWidth == 0 || _viewBoxHeight == 0)
                {
                    _viewBoxWidth  = (int)svgDrawing.ActualHeight;
                    _viewBoxHeight = (int)svgDrawing.ActualHeight;
                }

                svgDrawing.Width      = double.NaN;
                svgDrawing.Height     = double.NaN;
                svgDrawing.RenderSize = new Size(_viewBoxWidth, _viewBoxHeight);

                svgDrawing.Source     = new DrawingImage(visualDrawing);

                if (bitmap != null && ((int)drawingBounds.Width < ImageWidth || (int)drawingBounds.Height < ImageHeight))
                {
                    svgDrawing.Width  = bitmap.Width;
                    svgDrawing.Height = bitmap.Height;
                }

                svgCanvas.Width  = bitmap.Width + 10;
                svgCanvas.Height = bitmap.Height + 10;
            }
            catch (Exception ex)
            {
                svgDrawing.Source = null;
                Debug.WriteLine(ex.ToString());
            }

            return true;
        }

        public void UnloadDocument()
        {
            if (svgDrawing != null)
            {
                svgDrawing.Source = null;
//                svgDrawing.UnloadDiagrams();
            }
            if (pngResult != null)
            {
                pngResult.Source = null;
            }
        }

        #endregion

        #region Protected Methods

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
        }

        #endregion

        #region Private Event Handlers

        private void OnPageLoaded(object sender, RoutedEventArgs e)
        {
            RowDefinition rowTab = rightGrid.RowDefinitions[2];
            rowTab.Height = new GridLength((this.ActualHeight - 8) / 2, GridUnitType.Pixel);
        }

        private void OnPageSizeChanged(object sender, SizeChangedEventArgs e)
        {
            RowDefinition rowTab = rightGrid.RowDefinitions[2];
            rowTab.Height = new GridLength((this.ActualHeight - 8) / 2, GridUnitType.Pixel);
        }

        #endregion
    }
}
