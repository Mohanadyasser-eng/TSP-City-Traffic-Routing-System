
using System.Drawing.Drawing2D;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TSP_City_Traffic_Routing_System
{
    public partial class Form1 : Form
    {
        public class edges
        {
            [JsonPropertyName("to")]
            public int to;

            [JsonPropertyName("distance_km")]
            public double? weight;

            [JsonPropertyName("route_name")]
            public string? roadName;
        }

        public class vertices
        {
            [JsonPropertyName("id")]
            public int id;

            [JsonPropertyName("name")]
            public string name = "";

            [JsonPropertyName("edges")]
            public List<edges> edges = new List<edges>();

            public int x;
            public int y;
        }

        public class GraphData
        {
            [JsonPropertyName("vertices")]
            public List<vertices> vertices = new List<vertices>();
        }

        public List<vertices> cities = new List<vertices>();

        private string JsonFileName = "egypt_governorates_direct_routes_with_streets.json";
        private string MapImageFileName = "Egypt.png";

        private Dictionary<string, PointF> CityPositions = new Dictionary<string, PointF>()
        {
            ["Alexandria"] = new PointF(0.411f, 0.065f),
            ["Beheira"] = new PointF(0.443f, 0.119f),
            ["Kafr El Sheikh"] = new PointF(0.509f, 0.049f),
            ["Gharbia"] = new PointF(0.513f, 0.088f),
            ["Monufia"] = new PointF(0.507f, 0.132f),
            ["Dakahlia"] = new PointF(0.562f, 0.084f),
            ["Damietta"] = new PointF(0.583f, 0.039f),
            ["Port Said"] = new PointF(0.639f, 0.062f),
            ["Sharqia"] = new PointF(0.568f, 0.139f),
            ["Qalyubia"] = new PointF(0.533f, 0.152f),
            ["Ismailia"] = new PointF(0.622f, 0.126f),
            ["Cairo"] = new PointF(0.560f, 0.183f),
            ["Giza"] = new PointF(0.509f, 0.194f),
            ["Suez"] = new PointF(0.622f, 0.183f),
            ["Faiyum"] = new PointF(0.471f, 0.258f),
            ["Fayoum"] = new PointF(0.471f, 0.258f),
            ["Beni Suef"] = new PointF(0.460f, 0.303f),
            ["Minya"] = new PointF(0.477f, 0.374f),
            ["Assiut"] = new PointF(0.513f, 0.465f),
            ["Sohag"] = new PointF(0.554f, 0.526f),
            ["Qena"] = new PointF(0.607f, 0.577f),
            ["Luxor"] = new PointF(0.656f, 0.617f),
            ["Aswan"] = new PointF(0.670f, 0.781f),
            ["Red Sea"] = new PointF(0.721f, 0.497f),
            ["New Valley"] = new PointF(0.341f, 0.645f),
            ["Matrouh"] = new PointF(0.170f, 0.219f),
            ["North Sinai"] = new PointF(0.755f, 0.148f),
            ["South Sinai"] = new PointF(0.755f, 0.335f)
        };

        private Dictionary<string, Point> LabelOffsets = new Dictionary<string, Point>()
        {
            ["Alexandria"] = new Point(-14, -26),
            ["Beheira"] = new Point(-12, 4),
            ["Kafr El Sheikh"] = new Point(-12, -26),
            ["Gharbia"] = new Point(-12, -2),
            ["Monufia"] = new Point(-12, 4),
            ["Qalyubia"] = new Point(-12, 16),
            ["Giza"] = new Point(-12, 8),
            ["Dakahlia"] = new Point(12, -6),
            ["Damietta"] = new Point(10, -18),
            ["Port Said"] = new Point(14, -2),
            ["Sharqia"] = new Point(4, -17),
            ["Ismailia"] = new Point(12, 2),
            ["Cairo"] = new Point(0, 17),
            ["Suez"] = new Point(12, 8)
        };

        private Dictionary<string, List<PointF>> roadGeometry = new Dictionary<string, List<PointF>>();

        private void LoadRoadGeometry()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "road_geometry.json");
            if (!File.Exists(path)) return;

            var raw = JsonSerializer.Deserialize<Dictionary<string, List<float[]>>>(File.ReadAllText(path));
            if (raw == null) return;

            foreach (var kv in raw)
                roadGeometry[kv.Key] = kv.Value.Select(p => new PointF(p[0], p[1])).ToList();
        }

        private Image? mapImage;
        private Dictionary<int, PointF> cityPoints = new Dictionary<int, PointF>();
        private vertices? startCity;
        private List<vertices> destinations = new List<vertices>();
        private vertices? hoveredCity;
        private List<int> route = new List<int>();
        private int routeTurnaroundIndex;
        private bool syncing = false;

        private Color normalColor = Color.FromArgb(47, 140, 255);
        private Color startColor = Color.FromArgb(34, 197, 94);
        private Color destinationColor = Color.FromArgb(239, 68, 68);
        private Color hoverColor = Color.FromArgb(255, 193, 7);
        private Color routeColor = Color.FromArgb(255, 176, 32);

        private Font labelFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            bool loaded = LoadGraph();

            LoadMap();
            BuildCityPositions();
            PopulateComboBoxes();
            LoadRoadGeometry();

            mapCanvas.Paint += mapCanvas_Paint;
            mapCanvas.MouseMove += mapCanvas_MouseMove;
            mapCanvas.MouseLeave += mapCanvas_MouseLeave;
            mapCanvas.MouseClick += mapCanvas_MouseClick;

            FormClosed += (s, args) =>
            {
                mapImage?.Dispose();
                labelFont.Dispose();
            };

            UpdateUI();

            if (!loaded)
            {
                cmbFrom.Enabled = false;
                clbDestinations.Enabled = false;
                btnSelectAll.Enabled = false;
            }
        }

        private bool LoadGraph()
        {
            string path = Path.Combine(AppContext.BaseDirectory, JsonFileName);

            try
            {
                string json = File.ReadAllText(path);

                JsonSerializerOptions options = new JsonSerializerOptions
                {
                    IncludeFields = true,
                    PropertyNameCaseInsensitive = true
                };

                GraphData? data = JsonSerializer.Deserialize<GraphData>(json, options);

                if (data == null || data.vertices.Count == 0)
                    throw new Exception("No governorates found in the JSON file.");

                cities = data.vertices;

                return true;
            }
            catch (Exception ex)
            {
                cities.Clear();

                SetStatus("Could not load data: " + ex.Message, true);

                MessageBox.Show(
                    "Could not load the JSON file.\n\n" + ex.Message,
                    "Data Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );

                return false;
            }
        }

        private void LoadMap()
        {
            string path = Path.Combine(AppContext.BaseDirectory, MapImageFileName);

            try
            {
                using (FileStream stream = new FileStream(path, FileMode.Open))
                using (Image image = Image.FromStream(stream))
                {
                    mapImage = new Bitmap(image);
                }
            }
            catch (Exception ex)
            {
                mapImage = null;

                SetStatus("Could not load map: " + ex.Message, true);

                MessageBox.Show(
                    "Could not load Egypt.png.\n\n" + ex.Message,
                    "Image Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        private void BuildCityPositions()
        {
            cityPoints.Clear();

            foreach (vertices city in cities)
            {
                if (CityPositions.ContainsKey(city.name))
                {
                    cityPoints[city.id] = CityPositions[city.name];
                }
                else
                {
                    SetStatus("Position not found for: " + city.name, true);
                }
            }
        }

        private void PopulateComboBoxes()
        {
            syncing = true;

            cmbFrom.Items.Clear();
            clbDestinations.Items.Clear();

            foreach (vertices city in cities)
            {
                cmbFrom.Items.Add(city.name);
                clbDestinations.Items.Add(city.name, false);
            }

            cmbFrom.SelectedIndex = -1;

            syncing = false;
        }

        private void SelectCity(vertices city)
        {
            if (startCity == null)
            {
                startCity = city;
                destinations.Remove(city);
                route.Clear();

                SetStatus("Start city: " + city.name);
            }
            else if (city == startCity)
            {
                SetStatus("This city is already the start city.", true);
                return;
            }
            else
            {
                if (destinations.Contains(city))
                    destinations.Remove(city);
                else
                    destinations.Add(city);

                route.Clear();

                SetStatus(destinations.Count + " destination(s) selected.");
            }

            UpdateUI();
        }

        private void SetStartCity(vertices city)
        {
            startCity = city;

            destinations.Remove(city);
            route.Clear();

            SetStatus("Start city: " + city.name);

            UpdateUI();
        }

        private void cmbFrom_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (syncing)
                return;

            if (cmbFrom.SelectedIndex >= 0)
                startCity = cities[cmbFrom.SelectedIndex];
            else
                startCity = null;

            if (startCity != null)
                destinations.Remove(startCity);

            route.Clear();

            SetStatus(startCity == null
                ? "Ready."
                : "Start city: " + startCity.name);

            UpdateUI();
        }

        private void clbDestinations_ItemCheck(object? sender, ItemCheckEventArgs e)
        {
            if (syncing)
                return;

            vertices city = cities[e.Index];

            if (e.NewValue == CheckState.Checked)
            {
                if (city == startCity)
                {
                    e.NewValue = CheckState.Unchecked;
                    SetStatus("Start city cannot be a destination.", true);
                    return;
                }

                if (!destinations.Contains(city))
                    destinations.Add(city);
            }
            else
            {
                destinations.Remove(city);
            }

            route.Clear();

            SetStatus(destinations.Count + " destination(s) selected.");

            UpdateSummary();
        }

        private void btnSelectAll_Click(object? sender, EventArgs e)
        {
            if (startCity == null)
            {
                SetStatus("Select the start city first.", true);
                return;
            }

            destinations.Clear();

            foreach (vertices city in cities)
            {
                if (city != startCity)
                    destinations.Add(city);
            }

            route.Clear();

            SetStatus("All other governorates selected.");

            UpdateUI();
        }

        private void btnClear_Click(object? sender, EventArgs e)
        {
            startCity = null;

            destinations.Clear();
            route.Clear();

            SetStatus("Selection cleared.");

            UpdateUI();
        }

        private void btnFindRoute_Click(object? sender, EventArgs e)
        {
            if (startCity == null || destinations.Count == 0)
                return;

            FindRoute(startCity, destinations);
        }

        // Exact TSP with dynamic programming (Held-Karp), as covered in the lecture.
        // Time O(n^2 * 2^n), space O(n * 2^n). Slide 20 shows DP stays practical up to ~20 cities.
        private const int MaxTourCities = 20;

        private void FindRoute(vertices start, List<vertices> destinations)
        {
            List<vertices> tour = new List<vertices> { start };

            foreach (vertices city in destinations)
            {
                if (city != start && !tour.Contains(city))
                    tour.Add(city);
            }

            if (tour.Count < 2)
            {
                SetStatus("Pick at least one destination to build a tour.", true);
                return;
            }

            if (tour.Count > MaxTourCities)
            {
                SetStatus("Too many cities for exact DP (limit is " + MaxTourCities + ").", true);

                MessageBox.Show(
                    "Dynamic programming needs O(n * 2^n) time and memory, so the exact\n" +
                    "algorithm is only used up to " + MaxTourCities + " cities.\n\n" +
                    "You selected " + tour.Count + " cities. Uncheck a few and try again.",
                    "Too Many Cities",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );

                return;
            }

            Dictionary<int, int> indexOf = new Dictionary<int, int>();

            for (int i = 0; i < cities.Count; i++)
                indexOf[cities[i].id] = i;

            // The JSON only links bordering governorates, but the DP needs a distance
            // for every pair, so fill the matrix with shortest road paths first.
            (double[,] road, int[,] next) = BuildAllPairsShortestPaths(indexOf);

            double[,] d = new double[tour.Count, tour.Count];

            for (int i = 0; i < tour.Count; i++)
            {
                for (int j = 0; j < tour.Count; j++)
                {
                    d[i, j] = road[indexOf[tour[i].id], indexOf[tour[j].id]];

                    if (i != j && !double.IsFinite(d[i, j]))
                    {
                        SetStatus("No road connects " + tour[i].name + " to " + tour[j].name + ".", true);
                        return;
                    }
                }
            }

            if (!RunHeldKarp(d, out int[] order, out double total))
                return;

            List<int> path = ExpandTour(tour, order, indexOf, next);
            DrawRoute(path);
            routeTurnaroundIndex = path.LastIndexOf(tour[order[order.Length - 1] + 1].id);

            List<string> names = new List<string> { start.name };

            foreach (int stop in order)
                names.Add(tour[stop + 1].name);

            names.Add(start.name);

            SetStatus(string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "Optimal tour: {0:N0} km, {1} cities.\n{2}",
                total,
                tour.Count,
                string.Join(" → ", names)
            ));
        }

        // Floyd-Warshall: shortest distance between every pair of governorates,
        // plus the next hop so each leg can be expanded into real roads.
        private (double[,] distance, int[,] next) BuildAllPairsShortestPaths(
            Dictionary<int, int> indexOf)
        {
            int n = cities.Count;

            double[,] distance = new double[n, n];
            int[,] next = new int[n, n];

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    distance[i, j] = i == j ? 0 : double.PositiveInfinity;
                    next[i, j] = -1;
                }
            }

            foreach (vertices city in cities)
            {
                int from = indexOf[city.id];

                foreach (edges edge in city.edges)
                {
                    if (!indexOf.TryGetValue(edge.to, out int to))
                        continue;

                    double weight = edge.weight ?? double.PositiveInfinity;

                    if (weight < distance[from, to])
                    {
                        distance[from, to] = weight;
                        next[from, to] = to;
                    }
                }
            }

            for (int k = 0; k < n; k++)
            {
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        if (distance[i, k] + distance[k, j] < distance[i, j])
                        {
                            distance[i, j] = distance[i, k] + distance[k, j];
                            next[i, j] = next[i, k];
                        }
                    }
                }
            }

            return (distance, next);
        }

        // C(S, i) = minimum cost of starting at city 1, visiting every city in S
        // and ending at city i. City 0 of the tour is the fixed start city.
        private bool RunHeldKarp(double[,] d, out int[] order, out double total)
        {
            int m = d.GetLength(0) - 1;          // cities after the start
            int subsets = 1 << m;

            double[,] cost = new double[subsets, m];
            int[,] previous = new int[subsets, m];

            for (int mask = 0; mask < subsets; mask++)
            {
                for (int i = 0; i < m; i++)
                {
                    cost[mask, i] = double.PositiveInfinity;
                    previous[mask, i] = -1;
                }
            }

            // Base case: only the start city and city i -> direct road.
            for (int i = 0; i < m; i++)
                cost[1 << i, i] = d[0, i + 1];

            for (int mask = 1; mask < subsets; mask++)
            {
                for (int i = 0; i < m; i++)
                {
                    if ((mask & (1 << i)) == 0)
                        continue;

                    int withoutI = mask ^ (1 << i);

                    if (withoutI == 0)
                        continue;

                    for (int j = 0; j < m; j++)
                    {
                        if ((withoutI & (1 << j)) == 0)
                            continue;

                        double candidate = cost[withoutI, j] + d[j + 1, i + 1];

                        if (candidate < cost[mask, i])
                        {
                            cost[mask, i] = candidate;
                            previous[mask, i] = j;
                        }
                    }
                }
            }

            // Every city visited: pick the cheapest last city, then go home.
            int full = subsets - 1;

            double best = double.PositiveInfinity;
            int last = -1;

            for (int i = 0; i < m; i++)
            {
                double candidate = cost[full, i] + d[i + 1, 0];

                if (candidate < best)
                {
                    best = candidate;
                    last = i;
                }
            }

            if (last < 0 || !double.IsFinite(best))
            {
                order = Array.Empty<int>();
                total = 0;

                SetStatus("No complete tour exists for this selection.", true);

                return false;
            }

            // Trace the stored choices backwards to recover the optimal tour.
            List<int> reversed = new List<int>();

            int maskNow = full;
            int current = last;

            while (true)
            {
                reversed.Add(current);

                int step = previous[maskNow, current];

                if (step < 0)
                    break;

                maskNow ^= (1 << current);
                current = step;
            }

            reversed.Reverse();

            order = reversed.ToArray();
            total = best;

            return true;
        }

        // Turns the city sequence into the full road path, inserting the
        // intermediate governorates travelled through between two stops.
        private List<int> ExpandTour(
            List<vertices> tour,
            int[] order,
            Dictionary<int, int> indexOf,
            int[,] next)
        {
            List<int> sequence = new List<int> { 0 };

            // Held-Karp indexes the cities after the start from 0, so shift back
            // to positions in the tour (start city sits at position 0).
            foreach (int stop in order)
                sequence.Add(stop + 1);

            sequence.Add(0);

            List<int> path = new List<int> { tour[0].id };

            for (int step = 0; step < sequence.Count - 1; step++)
            {
                int from = indexOf[tour[sequence[step]].id];
                int to = indexOf[tour[sequence[step + 1]].id];

                int hop = next[from, to];

                while (hop != -1 && hop != to)
                {
                    path.Add(cities[hop].id);
                    hop = next[hop, to];
                }

                path.Add(tour[sequence[step + 1]].id);
            }

            return path;
        }

        public void DrawRoute(List<int> cityIds)
        {
            route = new List<int>(cityIds);
            routeTurnaroundIndex = route.Count - 1;
            UpdateSummary();
            mapCanvas.Invalidate();
        }

        private void btnRouteDetails_Click(object? sender, EventArgs e)
        {
            if (route.Count > 1)
                ShowRoadDetails("Route details", route);
        }

        private void ShowRoadDetails(string title, List<int> path)
        {
            int turnIndex = Math.Clamp(routeTurnaroundIndex, 0, path.Count - 1);
            DataGridView outboundGrid = CreateRouteDetailsGrid();
            DataGridView returnGrid = CreateRouteDetailsGrid();
            double outboundDistance = AddRouteDetailsRows(outboundGrid, path, 0, turnIndex);
            double returnDistance = AddRouteDetailsRows(returnGrid, path, turnIndex, path.Count - 1);

            var heading = new Label
            {
                Dock = DockStyle.Fill,
                Text = $"Total distance: {outboundDistance + returnDistance:0.#} km",
                Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(24, 40, 68),
                TextAlign = ContentAlignment.MiddleLeft
            };

            Panel outboundSection = CreateRouteSection(
                $"Going route  •  {outboundDistance:0.#} km", outboundGrid);
            Panel returnSection = CreateRouteSection(
                $"Returning route  •  {returnDistance:0.#} km", returnGrid);

            var closeButton = new Button
            {
                Text = "Close",
                DialogResult = DialogResult.OK,
                Width = 100,
                Height = 36,
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            closeButton.FlatAppearance.BorderSize = 0;

            var footer = new Panel { Dock = DockStyle.Fill };
            footer.Controls.Add(closeButton);
            footer.Resize += (sender, args) =>
                closeButton.Location = new Point(footer.ClientSize.Width - closeButton.Width, 4);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(20),
                BackColor = Color.White
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.Controls.Add(heading, 0, 0);
            layout.Controls.Add(outboundSection, 0, 1);
            layout.Controls.Add(returnSection, 0, 2);
            layout.Controls.Add(footer, 0, 3);

            using var dlg = new Form
            {
                Text = title,
                ClientSize = new Size(900, 650),
                MinimumSize = new Size(700, 520),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 10f),
                AcceptButton = closeButton,
                CancelButton = closeButton
            };
            dlg.Controls.Add(layout);
            PrepareFadeIn(dlg);
            dlg.ShowDialog(this);
        }

        private DataGridView CreateRouteDetailsGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                EnableHeadersVisualStyles = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                Font = new Font("Segoe UI", 9f),
                GridColor = Color.FromArgb(230, 234, 241)
            };

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(37, 99, 235);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(5);
            grid.DefaultCellStyle.Padding = new Padding(5);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(24, 40, 68);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247, 249, 252);
            grid.RowTemplate.Height = 30;

            grid.Columns.Add("stop", "#");
            grid.Columns.Add("from", "From");
            grid.Columns.Add("to", "To");
            grid.Columns.Add("road", "Road");
            grid.Columns.Add("distance", "Distance (km)");
            grid.Columns[0].FillWeight = 35;
            grid.Columns[1].FillWeight = 120;
            grid.Columns[2].FillWeight = 120;
            grid.Columns[3].FillWeight = 160;
            grid.Columns[4].FillWeight = 75;
            return grid;
        }

        private Panel CreateRouteSection(string title, DataGridView grid)
        {
            var heading = new Label
            {
                Dock = DockStyle.Top,
                Height = 30,
                Text = title,
                Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 82, 105),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var section = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 0, 6) };
            section.Controls.Add(grid);
            section.Controls.Add(heading);
            return section;
        }

        private double AddRouteDetailsRows(DataGridView grid, List<int> path, int firstIndex, int lastIndex)
        {
            double totalDistance = 0;
            for (int i = firstIndex; i < lastIndex; i++)
            {
                vertices? from = cities.Find(city => city.id == path[i]);
                vertices? to = cities.Find(city => city.id == path[i + 1]);
                edges? edge = from?.edges.Find(item => item.to == path[i + 1]);
                double distance = edge?.weight ?? 0;
                totalDistance += distance;

                grid.Rows.Add(
                    i - firstIndex + 1,
                    from?.name ?? "Unknown city",
                    to?.name ?? "Unknown city",
                    edge?.roadName ?? "Unnamed road",
                    distance.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
            }

            return totalDistance;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Shift | Keys.R))
            {
                DrawRoute(new List<int> { 3, 17, 5, 1, 2, 26, 25, 24 });

                SetStatus("Debug route displayed.");

                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void UpdateUI()
        {
            syncing = true;

            if (startCity == null)
                cmbFrom.SelectedIndex = -1;
            else
                cmbFrom.SelectedIndex = cities.IndexOf(startCity);

            for (int i = 0; i < clbDestinations.Items.Count; i++)
            {
                clbDestinations.SetItemChecked(
                    i,
                    destinations.Contains(cities[i])
                );
            }

            syncing = false;

            UpdateSummary();
        }

        private void UpdateSummary()
        {
            lblFromSelected.Text = "From: " +
                (startCity == null ? "—" : startCity.name);

            lblToSelected.Text = destinations.Count == 0
                ? "Destinations: —"
                : "Destinations: " + destinations.Count + " selected";

            btnFindRoute.Enabled = startCity != null && destinations.Count > 0;
            btnRouteDetails.Enabled = route.Count > 1;
            btnRouteDetails.BackColor = btnRouteDetails.Enabled
                ? Color.FromArgb(37, 99, 235)
                : Color.FromArgb(170, 180, 200);

            btnFindRoute.BackColor = btnFindRoute.Enabled
                ? Color.FromArgb(37, 99, 235)
                : Color.FromArgb(170, 180, 200);

            mapCanvas.Invalidate();
        }

        private void SetStatus(string message, bool warning = false)
        {
            lblStatus.Text = message;

            lblStatus.ForeColor = warning
                ? Color.FromArgb(146, 64, 14)
                : Color.FromArgb(24, 40, 68);

            lblStatus.BackColor = warning
                ? Color.FromArgb(254, 243, 199)
                : Color.FromArgb(237, 241, 247);
        }

        private RectangleF GetImageRect()
        {
            float padding = 12;

            float availableWidth = mapCanvas.ClientSize.Width - padding * 2;
            float availableHeight = mapCanvas.ClientSize.Height - padding * 2;

            if (availableWidth <= 0 || availableHeight <= 0)
                return RectangleF.Empty;

            float imageWidth = mapImage == null ? 881 : mapImage.Width;
            float imageHeight = mapImage == null ? 775 : mapImage.Height;

            float scale = Math.Min(
                availableWidth / imageWidth,
                availableHeight / imageHeight
            );

            float width = imageWidth * scale;
            float height = imageHeight * scale;

            float x = padding + (availableWidth - width) / 2;
            float y = padding + (availableHeight - height) / 2;

            return new RectangleF(x, y, width, height);
        }

        private PointF GetCityPoint(vertices city, RectangleF rect)
        {
            PointF position = cityPoints[city.id];

            return new PointF(
                rect.X + position.X * rect.Width,
                rect.Y + position.Y * rect.Height
            );
        }

        private vertices? GetClickedCity(Point mouse)
        {
            RectangleF rect = GetImageRect();

            foreach (vertices city in cities)
            {
                if (!cityPoints.ContainsKey(city.id))
                    continue;

                PointF point = GetCityPoint(city, rect);

                float dx = point.X - mouse.X;
                float dy = point.Y - mouse.Y;

                float distance = (float)Math.Sqrt(dx * dx + dy * dy);

                if (distance <= 11)
                    return city;
            }

            return null;
        }

        private void mapCanvas_MouseMove(object? sender, MouseEventArgs e)
        {
            vertices? city = GetClickedCity(e.Location);

            if (city != hoveredCity)
            {
                hoveredCity = city;

                mapCanvas.Cursor = city == null
                    ? Cursors.Default
                    : Cursors.Hand;

                mapCanvas.Invalidate();
            }
        }

        private void mapCanvas_MouseLeave(object? sender, EventArgs e)
        {
            hoveredCity = null;

            mapCanvas.Invalidate();
        }

        private void mapCanvas_MouseClick(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left &&
                e.Button != MouseButtons.Right)
                return;

            vertices? city = GetClickedCity(e.Location);

            if (city == null)
                return;

            if (e.Button == MouseButtons.Right)
                SetStartCity(city);
            else
                SelectCity(city);
        }

        private void mapCanvas_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            RectangleF rect = GetImageRect();

            if (rect.IsEmpty)
                return;

            TrackSelectionChanges();

            DrawMap(g, rect);
            DrawRoute(g, rect);
            DrawEffects(g, rect);
            DrawCities(g, rect);
            DrawCityNames(g, rect);
        }

        private void DrawMap(Graphics g, RectangleF rect)
        {
            if (mapImage != null)
            {
                DrawCachedMap(g, rect, mapImage);
            }
            else
            {
                g.Clear(Color.LightGray);

                g.DrawString(
                    "Egypt.png not found",
                    Font,
                    Brushes.Black,
                    rect.Location
                );
            }
        }

        private void DrawRoute(Graphics g, RectangleF rect)
        {
            if (route.Count < 2)
                return;

            List<PointF> fractions = new List<PointF>();

            for (int i = 0; i < route.Count - 1; i++)
            {
                int a = route[i], b = route[i + 1];
                string key = Math.Min(a, b) + "-" + Math.Max(a, b);

                if (roadGeometry.TryGetValue(key, out List<PointF>? geo))
                {
                    List<PointF> seg = new List<PointF>(geo);
                    if (a > b) seg.Reverse();          // file stores the smaller id first
                    fractions.AddRange(seg);
                }
                else
                {
                    if (cityPoints.ContainsKey(a)) fractions.Add(cityPoints[a]);
                    if (cityPoints.ContainsKey(b)) fractions.Add(cityPoints[b]);
                }
            }

            if (fractions.Count < 2)
                return;

            PointF[] points = fractions
                .Select(p => new PointF(rect.X + p.X * rect.Width, rect.Y + p.Y * rect.Height))
                .ToArray();

            RenderRoute(g, points);
        }

        private void DrawCities(Graphics g, RectangleF rect)
        {
            foreach (vertices city in cities)
            {
                if (city != startCity &&
                    !destinations.Contains(city) &&
                    city != hoveredCity)
                {
                    DrawDot(g, rect, city, normalColor, 6);
                }
            }

            if (hoveredCity != null &&
                hoveredCity != startCity &&
                !destinations.Contains(hoveredCity))
            {
                DrawDot(g, rect, hoveredCity, hoverColor, 8.5f);
            }

            if (startCity != null)
                DrawDot(g, rect, startCity, startColor, 9.5f);

            foreach (vertices city in destinations)
            {
                DrawDot(g, rect, city, destinationColor, 8.5f);
            }
        }

        private void DrawDot(
            Graphics g,
            RectangleF rect,
            vertices city,
            Color color,
            float radius)
        {
            if (!cityPoints.ContainsKey(city.id))
                return;

            PointF point = GetCityPoint(city, rect);
            radius = AnimatedRadius(city, radius);

            using SolidBrush brush = new SolidBrush(color);
            using Pen pen = new Pen(Color.White, 2);
            using SolidBrush shadow = new SolidBrush(Color.FromArgb(50, 10, 20, 40));

            g.FillEllipse(
                shadow,
                point.X - radius - 0.5f,
                point.Y - radius + 1.5f,
                radius * 2 + 1,
                radius * 2 + 1
            );

            g.FillEllipse(
                brush,
                point.X - radius,
                point.Y - radius,
                radius * 2,
                radius * 2
            );

            g.DrawEllipse(
                pen,
                point.X - radius,
                point.Y - radius,
                radius * 2,
                radius * 2
            );
        }

        private void DrawCityNames(Graphics g, RectangleF rect)
        {
            foreach (vertices city in cities)
            {
                if (!cityPoints.ContainsKey(city.id))
                    continue;

                PointF point = GetCityPoint(city, rect);

                int dx = 11;
                int dy = 0;
                int alignment = 1;

                if (LabelOffsets.ContainsKey(city.name))
                {
                    Point offset = LabelOffsets[city.name];

                    dx = offset.X;
                    dy = offset.Y;

                    if (dx < 0)
                        alignment = -1;
                    else if (dx == 0)
                        alignment = 0;
                }

                float x = point.X + dx;
                float y = point.Y + dy;

                using StringFormat format = new StringFormat();

                if (alignment == -1)
                    format.Alignment = StringAlignment.Far;
                else if (alignment == 0)
                    format.Alignment = StringAlignment.Center;
                else
                    format.Alignment = StringAlignment.Near;

                format.LineAlignment = StringAlignment.Center;

                using SolidBrush outline = new SolidBrush(Color.FromArgb(220, 10, 20, 40));

                g.DrawString(city.name, labelFont, outline, x - 1, y, format);
                g.DrawString(city.name, labelFont, outline, x + 1, y, format);
                g.DrawString(city.name, labelFont, outline, x, y - 1, format);
                g.DrawString(city.name, labelFont, outline, x, y + 1, format);

                using SolidBrush text = new SolidBrush(city == hoveredCity ? hoverColor : Color.White);

                g.DrawString(city.name, labelFont, text, x, y, format);
            }
        }

    }
}
