namespace TSP_City_Traffic_Routing_System
{

    public class MapCanvas : Panel
    {
        public MapCanvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
        }
    }
}
