using System.Windows.Forms;
using System.Xml.Linq;
using static System.Net.WebRequestMethods;

// Source - https://stackoverflow.com/a/77994424
// Posted by Holy semicolon, modified by community. See post 'Timeline' for change history  $env:ASPNETCORE_ENVIRONMENT = "Development"
// Retrieved 2026-04-29, License - CC BY-SA 4.0
//ASPNETCORE_URLS = http://localhost:5025

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    Environment.SetEnvironmentVariable("ASPNETCORE_URLS", "http://localhost:5025");
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers()
    .AddJsonOptions(jsonOptions => {
        jsonOptions.JsonSerializerOptions.PropertyNamingPolicy = null;
    });
builder.Services.ConfigureHttpJsonOptions(jsonOptions =>
{
    jsonOptions.SerializerOptions.PropertyNamingPolicy = null;
});

Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
Console.WriteLine("$env: ASPNETCORE_ENVIRONMENT = \"Development\"");

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader();
        }
        else
        {
            var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
            if (origins is { Length: > 0 })
                policy.WithOrigins(origins);
            else
                policy.WithOrigins("http://localhost:7238", "http://localhost:5025");

            policy.AllowAnyMethod()
                .AllowAnyHeader();
        }
    });
});

var nombreCourantStore = new NombreCourantStore(8);
var outletStatusStore = new OutletStatusStore(8);
var getStatutIndexStore = new GetStatutIndexStore(new[] { 1, 2 });
var messageOfTheDayStore = new MessageOfTheDayStore("message of the day");
var currentLotStore = new CurrentLotStore(
    nomVariete: "Hass",
    nomEspece: "Avocado",
    nomParcelle: "Hass Orchard Fresno",
    numeroLot: 137);
var outletArticleStore = new OutletArticleStore(new[]
{
    new[]
    {
        new ArticlePair(0, "Q1-C2-MRL"),
        new ArticlePair(1, "Q2-C1-IFCO"),
        new ArticlePair(2, "Q3-C2-BIN"),
        new ArticlePair(3, "Q4-C4-ROT")
    },
    new[] { new ArticlePair(1, "Q2-C1-IFCO") },
    new[] { new ArticlePair(1, "Q2-C1-BIN") },
    new[] { new ArticlePair(1, "Q2-C1-ROT") },
    new[] { new ArticlePair(1, "Art123abc") },
    new[] { new ArticlePair(0, string.Empty) },
    new[] { new ArticlePair(0, string.Empty) },
    new[] { new ArticlePair(0, string.Empty) }
});
StartNombreCourantEditor(nombreCourantStore, outletStatusStore, getStatutIndexStore, messageOfTheDayStore, currentLotStore, outletArticleStore);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Development: many callers use HTTP only; redirecting to HTTPS causes ERR_CONNECTION_REFUSED
// when port 7238 is not in use or the client cannot use the dev certificate.
var configuredUrls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
var hasHttpsUrl = !string.IsNullOrWhiteSpace(configuredUrls)
    && configuredUrls.Contains("https://", StringComparison.OrdinalIgnoreCase);
if (!app.Environment.IsDevelopment() && hasHttpsUrl)
{
    app.UseHttpsRedirection();
}

app.UseCors();

app.MapPost("/OrpheaService", () => {
    return Results.Ok(new {
        liste_infos_sortieField = Array.Empty<string>()
    });
});

app.MapPost("/api/WebBinfillers/GetStatut", () => {
    //app.MapPost("/OrpheaService/GetStatut", () => {
    var listeIndex = getStatutIndexStore.GetValuesSnapshot();
    var hasListeIndex = listeIndex.Length > 0;
    return Results.Ok(new {
        Nom = "UnCl",
        Label = "Unknown Client",
        AdresseIPV4 = "localhost",
        TypeClient = "touchscreen.binfiller",
        ListeIndex = listeIndex,
        ListeNames = hasListeIndex ? Array.Empty<string>() : null,
        IsDynamic = hasListeIndex,
        IsInitDynamic = hasListeIndex,
        IsNeedUpdateDB = hasListeIndex
    });
});

app.MapPost("/api/WebBinfillers/GetArticlesImg", () => {
    //app.MapPost("/OrpheaService/GetArticlesImg", () => {
    var records = TryLoadArticlesImgFromXml() ?? GetDefaultArticlesImgRecords();
    return Results.Ok(new { records });
});

app.MapPost("/api/WebBinfillers/GetListInfo", () => {
    //app.MapPost("/OrpheaService/GetListInfo", () => {
    var nombreCourants = nombreCourantStore.GetValuesSnapshot();
    var currentLotValues = currentLotStore.GetValuesSnapshot();
    var outletArticles = outletArticleStore.GetSnapshot();
    var outletStatuses = outletStatusStore.GetValuesSnapshot();
    var messageOfTheDay = messageOfTheDayStore.GetValue();

    return Results.Ok(new {
        isInit = true,
        message = messageOfTheDay,
        currentLot = new {
            Adresse = "270074 E First St",
            Code_adherent = "MAF-DEM",
            Code_clone = currentLotValues.NomVariete,
            Code_espece = currentLotValues.NomEspece,
            Code_parcelle = currentLotValues.NomParcelle,
            Code_variete = currentLotValues.NomVariete,
            Cp = 12345,
            Date_recolte = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
            Nom_adherent = "Maf Industries",
            Nom_espece = currentLotValues.NomEspece,
            Nom_parcelle = currentLotValues.NomParcelle,
            Nom_clone = currentLotValues.NomVariete,
            Nom_variete = currentLotValues.NomVariete,
            Numero_lot = currentLotValues.NumeroLot,
            Surface = 1,
            Tel = "",
            Ville = "Traver"
        },
        listOutletData = new[] {
            new {
                consigne_nombre = 3999,
                consigne_poids = 300.0,
                liste_no_article = outletArticles[0].Select(x => x.Index).ToArray(),
                liste_nom_article = outletArticles[0].Select(x => x.Name).ToArray(),
                no_palox = 0,
                no_sortie = 1,
                nombre_courant = nombreCourants[0],
                poids_courant = 0.0,
                status = outletStatuses[0]
            },
            new {
                consigne_nombre = 100,
                consigne_poids = 300.0,
                liste_no_article = outletArticles[1].Select(x => x.Index).ToArray(),
                liste_nom_article = outletArticles[1].Select(x => x.Name).ToArray(),
                no_palox = 0,
                no_sortie = 2,
                nombre_courant = nombreCourants[1],
                poids_courant = 0.0,
                status = outletStatuses[1]
            },
            new {
                consigne_nombre = 100,
                consigne_poids = 300.0,
                liste_no_article = outletArticles[2].Select(x => x.Index).ToArray(),
                liste_nom_article = outletArticles[2].Select(x => x.Name).ToArray(),
                no_palox = 0,
                no_sortie = 3,
                nombre_courant = nombreCourants[2],
                poids_courant = 0.0,
                status = outletStatuses[2]
            },
            new {
                consigne_nombre = 100,
                consigne_poids = 300.0,
                liste_no_article = outletArticles[3].Select(x => x.Index).ToArray(),
                liste_nom_article = outletArticles[3].Select(x => x.Name).ToArray(),
                no_palox = 0,
                no_sortie = 4,
                nombre_courant = nombreCourants[3],
                poids_courant = 0.0,
                status = outletStatuses[3]
            },
            new {
                consigne_nombre = 100,
                consigne_poids = 300.0,
                liste_no_article = outletArticles[4].Select(x => x.Index).ToArray(),
                liste_nom_article = outletArticles[4].Select(x => x.Name).ToArray(),
                no_palox = 0,
                no_sortie = 5,
                nombre_courant = nombreCourants[4],
                poids_courant = 0.0,
                status = outletStatuses[4]
            },
            new {
                consigne_nombre = 100,
                consigne_poids = 300.0,
                liste_no_article = outletArticles[5].Select(x => x.Index).ToArray(),
                liste_nom_article = outletArticles[5].Select(x => x.Name).ToArray(),
                no_palox = 0,
                no_sortie = 6,
                nombre_courant = nombreCourants[5],
                poids_courant = 0.0,
                status = outletStatuses[5]
            },
            new {
                consigne_nombre = 100,
                consigne_poids = 300.0,
                liste_no_article = outletArticles[6].Select(x => x.Index).ToArray(),
                liste_nom_article = outletArticles[6].Select(x => x.Name).ToArray(),
                no_palox = 0,
                no_sortie = 7,
                nombre_courant = nombreCourants[6],
                poids_courant = 0.0,
                status = outletStatuses[6]
            },
            new {
                consigne_nombre = 100,
                consigne_poids = 300.0,
                liste_no_article = outletArticles[7].Select(x => x.Index).ToArray(),
                liste_nom_article = outletArticles[7].Select(x => x.Name).ToArray(),
                no_palox = 0,
                no_sortie = 8,
                nombre_courant = nombreCourants[7],
                poids_courant = 0.0,
                status = outletStatuses[7]
            }
        }
    });
});

app.Run();

static ArticlesImgRecord[]? TryLoadArticlesImgFromXml()
{
    var path = Path.Combine(AppContext.BaseDirectory, "ArticlesImg.xml");
    if (!System.IO.File.Exists(path))
        return null;

    try
    {
        var doc = XDocument.Load(path);
        var rowElements = doc.Root?.Element("records")?.Elements("Record");
        if (rowElements is null)
            return null;

        var list = new List<ArticlesImgRecord>();
        foreach (var el in rowElements)
        {
            list.Add(new ArticlesImgRecord
            {
                Index = el.Attribute("Index")?.Value ?? "",
                ArticleName = el.Attribute("ArticleName")?.Value ?? "",
                PLU = el.Attribute("PLU")?.Value ?? "",
                BoxesPerOrder = el.Attribute("BoxesPerOrder")?.Value ?? "",
                CountPerBox = el.Attribute("CountPerBox")?.Value ?? "",
                Size = el.Attribute("Size")?.Value ?? "",
                Grade = el.Attribute("Grade")?.Value ?? "",
                BoxLabel = el.Attribute("BoxLabel")?.Value ?? "",
                BoxImage = el.Attribute("BoxImage")?.Value ?? "",
                ImagePath = el.Attribute("ImagePath")?.Value ?? ""
            });
        }

        return list.Count > 0 ? list.ToArray() : null;
    }
    catch
    {
        return null;
    }
}

static ArticlesImgRecord[] GetDefaultArticlesImgRecords() =>
[
    new ArticlesImgRecord
    {
        Index = "0",
        ArticleName = "art1",
        PLU = "PLU1",
        BoxesPerOrder = "11",
        CountPerBox = "255",
        Size = "s211",
        Grade = "#7",
        BoxLabel = "MWP VF1",
        BoxImage = "Cawstone1",
        ImagePath = "./app/Images/Cawstone1.png"
    },
    new ArticlesImgRecord
    {
        Index = "1",
        ArticleName = "Q2-C1-IFCO",
        PLU = "PLU2",
        BoxesPerOrder = "12",
        CountPerBox = "32",
        Size = "s211",
        Grade = "#2",
        BoxLabel = "MWP VF2",
        BoxImage = "Cawston2",
        ImagePath = "./app/Images/Cawston2.png"
    },
    new ArticlesImgRecord
    {
        Index = "2",
        ArticleName = "Q3-C2-BIN",
        PLU = "PLU3",
        BoxesPerOrder = "14",
        CountPerBox = "40",
        Size = "s40",
        Grade = "#3",
        BoxLabel = "MWP VF3",
        BoxImage = "RPCWD 6416",
        ImagePath = "./app/Images/RPCWD 6416.png"
    },
    new ArticlesImgRecord
    {
        Index = "3",
        ArticleName = "Q4-C4-ROT",
        PLU = "PLU4",
        BoxesPerOrder = "16",
        CountPerBox = "28",
        Size = "s28",
        Grade = "#4",
        BoxLabel = "MWP VF4",
        BoxImage = "RPCDI 6416",
        ImagePath = "./app/Images/RPCDI 6416.png"
    },
    new ArticlesImgRecord
    {
        Index = "4",
        ArticleName = "Article5",
        PLU = "PLU5",
        BoxesPerOrder = "19",
        CountPerBox = "28",
        Size = "s111",
        Grade = "#5",
        BoxLabel = "MWP VF5",
        BoxImage = "TOTE",
        ImagePath = "./app/Images/TOTE.png"
    },
    new ArticlesImgRecord
    {
        Index = "5",
        ArticleName = "Article6",
        PLU = "PLU6",
        BoxesPerOrder = "22",
        CountPerBox = "28",
        Size = "s28",
        Grade = "#6",
        BoxLabel = "MWP VF6",
        BoxImage = "FLATORG",
        ImagePath = "./app/Images/FLATORG.png"
    },
    new ArticlesImgRecord
    {
        Index = "6",
        ArticleName = "Article7",
        PLU = "PLU7",
        BoxesPerOrder = "27",
        CountPerBox = "28",
        Size = "s28",
        Grade = "#7",
        BoxLabel = "MWP VF7",
        BoxImage = "MCCostco",
        ImagePath = "./app/Images/MCCostco.png"
    },
    new ArticlesImgRecord
    {
        Index = "8",
        ArticleName = "Article7",
        PLU = "PLU8",
        BoxesPerOrder = "30",
        CountPerBox = "28",
        Size = "s40",
        Grade = "#8",
        BoxLabel = "MWP VF5",
        BoxImage = "TOTEORG",
        ImagePath = "./app/Images/TOTEORG.png"
    }
];

static void StartNombreCourantEditor(
    NombreCourantStore store,
    OutletStatusStore outletStatusStore,
    GetStatutIndexStore getStatutIndexStore,
    MessageOfTheDayStore messageOfTheDayStore,
    CurrentLotStore currentLotStore,
    OutletArticleStore outletArticleStore)
{
    var uiThread = new Thread(() =>
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new NombreCourantForm(store, outletStatusStore, getStatutIndexStore, messageOfTheDayStore, currentLotStore, outletArticleStore));
    });

    uiThread.IsBackground = true;
    uiThread.Name = "NombreCourantEditorThread";
    uiThread.SetApartmentState(ApartmentState.STA);
    uiThread.Start();
}

sealed class MessageOfTheDayStore
{
    private string _value;
    private readonly object _syncRoot = new();

    public MessageOfTheDayStore(string initialValue)
    {
        _value = initialValue;
    }

    public string GetValue()
    {
        lock (_syncRoot)
        {
            return _value;
        }
    }

    public void SetValue(string value)
    {
        lock (_syncRoot)
        {
            _value = value;
        }
    }
}

sealed class CurrentLotStore
{
    private string _nomVariete;
    private string _nomEspece;
    private string _nomParcelle;
    private int _numeroLot;
    private readonly object _syncRoot = new();

    public CurrentLotStore(string nomVariete, string nomEspece, string nomParcelle, int numeroLot)
    {
        _nomVariete = nomVariete;
        _nomEspece = nomEspece;
        _nomParcelle = nomParcelle;
        _numeroLot = numeroLot;
    }

    public CurrentLotValues GetValuesSnapshot()
    {
        lock (_syncRoot)
        {
            return new CurrentLotValues(_nomVariete, _nomEspece, _nomParcelle, _numeroLot);
        }
    }

    public void SetNomVariete(string value)
    {
        lock (_syncRoot)
        {
            _nomVariete = value;
        }
    }

    public void SetNomEspece(string value)
    {
        lock (_syncRoot)
        {
            _nomEspece = value;
        }
    }

    public void SetNomParcelle(string value)
    {
        lock (_syncRoot)
        {
            _nomParcelle = value;
        }
    }

    public void SetNumeroLot(int value)
    {
        lock (_syncRoot)
        {
            _numeroLot = value;
        }
    }
}

readonly record struct CurrentLotValues(string NomVariete, string NomEspece, string NomParcelle, int NumeroLot);
readonly record struct ArticlePair(int Index, string Name);

sealed class ArticlesImgRecord
{
    public string Index { get; init; } = "";
    public string ArticleName { get; init; } = "";
    public string PLU { get; init; } = "";
    public string BoxesPerOrder { get; init; } = "";
    public string CountPerBox { get; init; } = "";
    public string Size { get; init; } = "";
    public string Grade { get; init; } = "";
    public string BoxLabel { get; init; } = "";
    public string BoxImage { get; init; } = "";
    public string ImagePath { get; init; } = "";
}

sealed class NombreCourantStore
{
    private readonly int[] _values;
    private readonly object _syncRoot = new();

    public NombreCourantStore(int count)
    {
        _values = new int[count];
    }

    public int Length => _values.Length;

    public int[] GetValuesSnapshot()
    {
        lock (_syncRoot)
        {
            return (int[])_values.Clone();
        }
    }

    public int GetValue(int index)
    {
        lock (_syncRoot)
        {
            return _values[index];
        }
    }

    public void SetValue(int index, int value)
    {
        lock (_syncRoot)
        {
            _values[index] = value;
        }
    }

    public int[] AddDeltaToAll(int delta)
    {
        lock (_syncRoot)
        {
            for (var i = 0; i < _values.Length; i++)
            {
                var nextValue = _values[i] + delta;
                _values[i] = Math.Max(0, nextValue);
            }

            return (int[])_values.Clone();
        }
    }

    public int[] ResetAllToZero()
    {
        lock (_syncRoot)
        {
            Array.Fill(_values, 0);
            return (int[])_values.Clone();
        }
    }
}

sealed class OutletStatusStore
{
    private readonly int[] _values;
    private readonly object _syncRoot = new();

    public OutletStatusStore(int count)
    {
        _values = new int[count];
    }

    public int[] GetValuesSnapshot()
    {
        lock (_syncRoot)
        {
            return (int[])_values.Clone();
        }
    }

    public int GetValue(int index)
    {
        lock (_syncRoot)
        {
            return _values[index];
        }
    }

    public void SetValue(int index, int value)
    {
        lock (_syncRoot)
        {
            _values[index] = value;
        }
    }
}

sealed class GetStatutIndexStore
{
    private readonly List<int> _values;
    private readonly object _syncRoot = new();

    public GetStatutIndexStore(IEnumerable<int> initialValues)
    {
        _values = initialValues.ToList();
    }

    public int[] GetValuesSnapshot()
    {
        lock (_syncRoot)
        {
            return _values.ToArray();
        }
    }

    public bool TryAdd(int value, out string error)
    {
        if (value < 0)
        {
            error = "ListeIndex value must be >= 0.";
            return false;
        }

        lock (_syncRoot)
        {
            _values.Add(value);
            error = string.Empty;
            return true;
        }
    }

    public bool TryRemoveAt(int itemIndex, out string error)
    {
        lock (_syncRoot)
        {
            if (itemIndex < 0 || itemIndex >= _values.Count)
            {
                error = "Invalid ListeIndex row.";
                return false;
            }

            _values.RemoveAt(itemIndex);
            error = string.Empty;
            return true;
        }
    }
}

sealed class OutletArticleStore
{
    private readonly List<List<ArticlePair>> _outletArticles;
    private readonly object _syncRoot = new();

    public OutletArticleStore(IEnumerable<IEnumerable<ArticlePair>> initialValues)
    {
        _outletArticles = initialValues
            .Select(x => x.ToList())
            .ToList();
    }

    public List<List<ArticlePair>> GetSnapshot()
    {
        lock (_syncRoot)
        {
            return _outletArticles
                .Select(x => x.ToList())
                .ToList();
        }
    }

    public List<ArticlePair> GetOutletSnapshot(int outletIndex)
    {
        lock (_syncRoot)
        {
            return _outletArticles[outletIndex].ToList();
        }
    }

    public int Count
    {
        get
        {
            lock (_syncRoot)
            {
                return _outletArticles.Count;
            }
        }
    }

    public bool TryAdd(int outletIndex, int articleIndex, string articleName, out string error)
    {
        if (articleIndex < 0)
        {
            error = "Article index must be >= 0.";
            return false;
        }

        lock (_syncRoot)
        {
            if (!IsValidOutlet(outletIndex))
            {
                error = "Invalid outlet number.";
                return false;
            }

            _outletArticles[outletIndex].Add(new ArticlePair(articleIndex, articleName));
            error = string.Empty;
            return true;
        }
    }

    public bool TryRemoveAt(int outletIndex, int itemIndex, out string error)
    {
        lock (_syncRoot)
        {
            if (!IsValidOutlet(outletIndex))
            {
                error = "Invalid outlet number.";
                return false;
            }

            var outlet = _outletArticles[outletIndex];
            if (itemIndex < 0 || itemIndex >= outlet.Count)
            {
                error = "Invalid article row.";
                return false;
            }

            outlet.RemoveAt(itemIndex);
            error = string.Empty;
            return true;
        }
    }

    private bool IsValidOutlet(int outletIndex) => outletIndex >= 0 && outletIndex < _outletArticles.Count;
}

sealed class NombreCourantForm : Form
{
    public NombreCourantForm(
        NombreCourantStore store,
        OutletStatusStore outletStatusStore,
        GetStatutIndexStore getStatutIndexStore,
        MessageOfTheDayStore messageOfTheDayStore,
        CurrentLotStore currentLotStore,
        OutletArticleStore outletArticleStore)
    {
        var currentLotValues = currentLotStore.GetValuesSnapshot();
        var messageOfTheDay = messageOfTheDayStore.GetValue();

        Text = "Nombre Courant Editor";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = store.Length + 8,
            Padding = new Padding(12)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(
            new Label
            {
                Text = "Current Lot nom_variete",
                AutoSize = true,
                Anchor = AnchorStyles.Left
            },
            0,
            0);

        var nomVarieteInput = new TextBox
        {
            Text = currentLotValues.NomVariete,
            Width = 120,
            Anchor = AnchorStyles.Left
        };
        nomVarieteInput.TextChanged += (_, _) => currentLotStore.SetNomVariete(nomVarieteInput.Text);
        table.Controls.Add(nomVarieteInput, 1, 0);

        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(
            new Label
            {
                Text = "Current Lot nom_espece",
                AutoSize = true,
                Anchor = AnchorStyles.Left
            },
            0,
            1);
        var nomEspeceInput = new TextBox
        {
            Text = currentLotValues.NomEspece,
            Width = 120,
            Anchor = AnchorStyles.Left
        };
        nomEspeceInput.TextChanged += (_, _) => currentLotStore.SetNomEspece(nomEspeceInput.Text);
        table.Controls.Add(nomEspeceInput, 1, 1);

        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(
            new Label
            {
                Text = "Current Lot nom_parcelle",
                AutoSize = true,
                Anchor = AnchorStyles.Left
            },
            0,
            2);
        var nomParcelleInput = new TextBox
        {
            Text = currentLotValues.NomParcelle,
            Width = 220,
            Anchor = AnchorStyles.Left
        };
        nomParcelleInput.TextChanged += (_, _) => currentLotStore.SetNomParcelle(nomParcelleInput.Text);
        table.Controls.Add(nomParcelleInput, 1, 2);

        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(
            new Label
            {
                Text = "Current Lot numero_lot",
                AutoSize = true,
                Anchor = AnchorStyles.Left
            },
            0,
            3);
        var numeroLotInput = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 1_000_000,
            Value = currentLotValues.NumeroLot,
            Width = 120,
            Anchor = AnchorStyles.Left
        };
        numeroLotInput.ValueChanged += (_, _) => currentLotStore.SetNumeroLot(Decimal.ToInt32(numeroLotInput.Value));
        table.Controls.Add(numeroLotInput, 1, 3);

        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(
            new Label
            {
                Text = "Message of the day",
                AutoSize = true,
                Anchor = AnchorStyles.Left
            },
            0,
            4);
        var messageOfTheDayInput = new TextBox
        {
            Text = messageOfTheDay,
            Width = 300,
            Anchor = AnchorStyles.Left
        };
        messageOfTheDayInput.TextChanged += (_, _) => messageOfTheDayStore.SetValue(messageOfTheDayInput.Text);
        table.Controls.Add(messageOfTheDayInput, 1, 4);

        var nombreCourantInputs = new List<NumericUpDown>(store.Length);
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(
            new Label
            {
                Text = "Sortie articles",
                AutoSize = true,
                Anchor = AnchorStyles.Left
            },
            0,
            5);

        var articleEditorPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0),
            Padding = new Padding(0),
            FlowDirection = FlowDirection.LeftToRight
        };

        var sortieSelector = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 85
        };
        for (var i = 0; i < outletArticleStore.Count; i++)
        {
            sortieSelector.Items.Add($"Sortie {i + 1}");
        }
        sortieSelector.SelectedIndex = 0;

        var articleListBox = new ListBox
        {
            Width = 260,
            Height = 95,
            Margin = new Padding(0, 0, 12, 8)
        };
        articleEditorPanel.Controls.Add(articleListBox);

        var articleIndexInput = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 1_000_000,
            Width = 80,
            Margin = new Padding(0, 3, 8, 8)
        };
        articleEditorPanel.Controls.Add(articleIndexInput);

        var articleNameInput = new TextBox
        {
            Width = 150,
            Margin = new Padding(0, 3, 8, 8)
        };
        articleEditorPanel.Controls.Add(articleNameInput);

        void RefreshArticleList()
        {
            var outletIndex = sortieSelector.SelectedIndex;
            var rows = outletArticleStore.GetOutletSnapshot(outletIndex);
            articleListBox.Items.Clear();

            foreach (var row in rows)
            {
                articleListBox.Items.Add($"{row.Index} -> {row.Name}");
            }
        }

        var addArticleButton = new Button
        {
            Text = "Add",
            AutoSize = true,
            Margin = new Padding(0, 2, 8, 8)
        };
        addArticleButton.Click += (_, _) =>
        {
            var outletIndex = sortieSelector.SelectedIndex;
            var articleIndex = Decimal.ToInt32(articleIndexInput.Value);
            var articleName = articleNameInput.Text;

            if (!outletArticleStore.TryAdd(outletIndex, articleIndex, articleName, out var error))
            {
                MessageBox.Show(error, "Cannot add article", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            articleNameInput.Clear();
            RefreshArticleList();
        };
        articleEditorPanel.Controls.Add(addArticleButton);

        var removeArticleButton = new Button
        {
            Text = "Remove Selected",
            AutoSize = true,
            Margin = new Padding(0, 2, 12, 8)
        };
        removeArticleButton.Click += (_, _) =>
        {
            var selectedItemIndex = articleListBox.SelectedIndex;
            var outletIndex = sortieSelector.SelectedIndex;
            if (!outletArticleStore.TryRemoveAt(outletIndex, selectedItemIndex, out var error))
            {
                MessageBox.Show(error, "Cannot remove article", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            RefreshArticleList();
        };
        articleEditorPanel.Controls.Add(removeArticleButton);
        sortieSelector.Margin = new Padding(0, 3, 0, 8);
        articleEditorPanel.Controls.Add(sortieSelector);

        sortieSelector.SelectedIndexChanged += (_, _) => RefreshArticleList();
        RefreshArticleList();
        table.Controls.Add(articleEditorPanel, 1, 5);

        var allControlsPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        var decrementAllButton = new Button
        {
            Text = "-1 All",
            AutoSize = true,
            Margin = new Padding(0, 2, 4, 0)
        };
        decrementAllButton.Click += (_, _) =>
        {
            var values = store.AddDeltaToAll(-1);
            for (var i = 0; i < values.Length; i++)
            {
                nombreCourantInputs[i].Value = values[i];
            }
        };
        allControlsPanel.Controls.Add(decrementAllButton);

        var incrementAllButton = new Button
        {
            Text = "+1 All",
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 0)
        };
        incrementAllButton.Click += (_, _) =>
        {
            var values = store.AddDeltaToAll(1);
            for (var i = 0; i < values.Length; i++)
            {
                nombreCourantInputs[i].Value = values[i];
            }
        };
        allControlsPanel.Controls.Add(incrementAllButton);

        var resetAllButton = new Button
        {
            Text = "Reset All",
            AutoSize = true,
            Margin = new Padding(8, 2, 0, 0)
        };
        resetAllButton.Click += (_, _) =>
        {
            var values = store.ResetAllToZero();
            for (var i = 0; i < values.Length; i++)
            {
                nombreCourantInputs[i].Value = values[i];
            }
        };
        allControlsPanel.Controls.Add(resetAllButton);

        var autoIncrementToggleButton = new Button
        {
            Text = "Auto +1 All: Off",
            AutoSize = true,
            Margin = new Padding(8, 2, 0, 0)
        };
        var autoIncrementTimer = new System.Windows.Forms.Timer
        {
            Interval = 1000
        };
        autoIncrementTimer.Tick += (_, _) =>
        {
            var values = store.AddDeltaToAll(1);
            for (var i = 0; i < values.Length; i++)
            {
                nombreCourantInputs[i].Value = values[i];
            }
        };
        var autoIncrementIntervalInput = new NumericUpDown
        {
            DecimalPlaces = 2,
            Increment = 0.05M,
            Minimum = 0.05M,
            Maximum = 60M,
            Value = 1M,
            Width = 70,
            Margin = new Padding(8, 2, 0, 0)
        };
        var autoIncrementIntervalLabel = new Label
        {
            Text = "sec",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(4, 6, 0, 0)
        };
        void ApplyAutoIncrementInterval()
        {
            var intervalMs = (int)Math.Round((double)autoIncrementIntervalInput.Value * 1000d);
            autoIncrementTimer.Interval = Math.Max(1, intervalMs);
        }
        autoIncrementIntervalInput.ValueChanged += (_, _) => ApplyAutoIncrementInterval();
        ApplyAutoIncrementInterval();
        autoIncrementToggleButton.Click += (_, _) =>
        {
            if (autoIncrementTimer.Enabled)
            {
                autoIncrementTimer.Stop();
                autoIncrementToggleButton.Text = "Auto +1 All: Off";
            }
            else
            {
                autoIncrementTimer.Start();
                autoIncrementToggleButton.Text = "Auto +1 All: On";
            }
        };
        allControlsPanel.Controls.Add(autoIncrementToggleButton);
        allControlsPanel.Controls.Add(autoIncrementIntervalInput);
        allControlsPanel.Controls.Add(autoIncrementIntervalLabel);
        FormClosed += (_, _) =>
        {
            autoIncrementTimer.Stop();
            autoIncrementTimer.Dispose();
        };
        table.Controls.Add(allControlsPanel, 1, 6);
        for (var i = 0; i < store.Length; i++)
        {
            var rowIndex = i;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var rowControlsPanel = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(0),
                Padding = new Padding(0),
                FlowDirection = FlowDirection.LeftToRight
            };

            var input = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 1_000_000,
                Value = store.GetValue(rowIndex),
                Width = 120,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 8, 0)
            };
            input.ValueChanged += (_, _) => store.SetValue(rowIndex, Decimal.ToInt32(input.Value));
            nombreCourantInputs.Add(input);
            rowControlsPanel.Controls.Add(input);
            var statusControlsPanel = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(0),
                Padding = new Padding(0),
                FlowDirection = FlowDirection.LeftToRight
            };

            var statusInput = new NumericUpDown
            {
                Minimum = -1000,
                Maximum = 1000,
                Value = outletStatusStore.GetValue(rowIndex),
                Width = 120,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 8, 0)
            };
            statusInput.ValueChanged += (_, _) => outletStatusStore.SetValue(rowIndex, Decimal.ToInt32(statusInput.Value));
            statusControlsPanel.Controls.Add(statusInput);

            var clearStatusButton = new Button
            {
                Text = "Clear",
                AutoSize = true,
                Margin = new Padding(0)
            };
            clearStatusButton.Click += (_, _) => statusInput.Value = 0;
            statusControlsPanel.Controls.Add(clearStatusButton);

            rowControlsPanel.Controls.Add(statusControlsPanel);
            table.Controls.Add(rowControlsPanel, 1, rowIndex + 7);
        }

        var listeIndexSectionStart = store.Length + 7;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(
            new Label
            {
                Text = "GetStatut ListeIndex",
                AutoSize = true,
                Anchor = AnchorStyles.Left
            },
            0,
            listeIndexSectionStart);

        var listeIndexPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0),
            Padding = new Padding(0),
            FlowDirection = FlowDirection.LeftToRight
        };

        var listeIndexListBox = new ListBox
        {
            Width = 180,
            Height = 95,
            Margin = new Padding(0, 0, 12, 8)
        };
        listeIndexPanel.Controls.Add(listeIndexListBox);

        var listeIndexInput = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 1_000_000,
            Width = 80,
            Margin = new Padding(0, 3, 8, 8)
        };
        listeIndexPanel.Controls.Add(listeIndexInput);

        void RefreshListeIndexList()
        {
            var values = getStatutIndexStore.GetValuesSnapshot();
            listeIndexListBox.Items.Clear();
            foreach (var value in values)
            {
                listeIndexListBox.Items.Add(value);
            }
        }

        var addListeIndexButton = new Button
        {
            Text = "Add",
            AutoSize = true,
            Margin = new Padding(0, 2, 8, 8)
        };
        addListeIndexButton.Click += (_, _) =>
        {
            var value = Decimal.ToInt32(listeIndexInput.Value);
            if (!getStatutIndexStore.TryAdd(value, out var error))
            {
                MessageBox.Show(error, "Cannot add ListeIndex", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            RefreshListeIndexList();
        };
        listeIndexPanel.Controls.Add(addListeIndexButton);

        var removeListeIndexButton = new Button
        {
            Text = "Remove Selected",
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 8)
        };
        removeListeIndexButton.Click += (_, _) =>
        {
            var selectedItemIndex = listeIndexListBox.SelectedIndex;
            if (!getStatutIndexStore.TryRemoveAt(selectedItemIndex, out var error))
            {
                MessageBox.Show(error, "Cannot remove ListeIndex", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            RefreshListeIndexList();
        };
        listeIndexPanel.Controls.Add(removeListeIndexButton);

        RefreshListeIndexList();
        table.Controls.Add(listeIndexPanel, 1, listeIndexSectionStart);

        Controls.Add(table);
    }
}
