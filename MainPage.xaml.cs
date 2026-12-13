using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;

namespace PM2E330145
{
    public partial class MainPage : ContentPage
    {
        // Cambia o agrega ubicaciones con sus coordenadas reales.
        private readonly (string Nombre, string Direccion, double Latitud, double Longitud)[] waypoints =
        {
            ("Sucursal 1", "Juticalpa", 14.6667, -86.2167),
            ("Sucursal 2", "Tegucigalpa", 14.0723, -87.1921),
            ("Sucursal 3", "Catacamas", 14.8333, -85.8833)
        };

        private Pin? pinUbicacionActual;

        public MainPage()
        {
            InitializeComponent();

            AgregarWaypoints();
            ObtenerUbicacion();
        }

        private void AgregarWaypoints()
        {
            foreach (var punto in waypoints)
            {
                mapa.Pins.Add(new Pin
                {
                    Label = punto.Nombre,
                    Address = punto.Direccion,
                    Location = new Location(punto.Latitud, punto.Longitud),
                    Type = PinType.Place
                });
            }

            // Centra el mapa en la primera ubicación de la lista.
            var primerPunto = waypoints[0];
            MirarPunto(new Location(primerPunto.Latitud, primerPunto.Longitud), 5);
        }

        private async void ObtenerUbicacion()
        {
            Location? ubicacion = await BuscarMiUbicacion();

            if (ubicacion != null)
            {
                MostrarPinUbicacionActual(ubicacion);
            }
        }

        private void MostrarPinUbicacionActual(Location ubicacion)
        {
            if (pinUbicacionActual == null)
            {
                pinUbicacionActual = new Pin
                {
                    Label = "Mi ubicación",
                    Address = "Ubicación actual del dispositivo",
                    Location = ubicacion,
                    Type = PinType.Place
                };

                mapa.Pins.Add(pinUbicacionActual);
            }
            else
            {
                pinUbicacionActual.Location = ubicacion;
            }
        }

        private async Task<Location?> BuscarMiUbicacion()
        {
            try
            {
                var permiso =
                    await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

                if (permiso != PermissionStatus.Granted)
                    return null;

                var peticion = new GeolocationRequest(
                    GeolocationAccuracy.Best,
                    TimeSpan.FromSeconds(10));

                return await Geolocation.Default.GetLocationAsync(peticion);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void MirarPunto(Location centro, double kilometros)
        {
            mapa.MoveToRegion(
                MapSpan.FromCenterAndRadius(
                    centro,
                    Distance.FromKilometers(kilometros)));
        }

        private Location PuntoInicial
        {
            get
            {
                var punto = waypoints[0];
                return new Location(punto.Latitud, punto.Longitud);
            }
        }

        private void OnAcercarClicked(object sender, EventArgs e) =>
            MirarPunto(PuntoInicial, 1);

        private void OnAlejarClicked(object sender, EventArgs e) =>
            MirarPunto(PuntoInicial, 10);

        private async void OnSucursalCercana(object sender, EventArgs e)
        {
            Location? ubicacion = await BuscarMiUbicacion();

            if (ubicacion == null)
            {
                await DisplayAlertAsync(
                    "Ubicación",
                    "No se pudo obtener tu ubicación. Revisa el permiso y que el GPS esté activado.",
                    "OK");
                return;
            }

            if (waypoints.Length == 0)
            {
                await DisplayAlertAsync("Sucursales", "No hay sucursales configuradas.", "OK");
                return;
            }

            var sucursalCercana = waypoints
                .Select(sucursal =>
                {
                    var punto = new Location(sucursal.Latitud, sucursal.Longitud);
                    var distanciaKm = Location.CalculateDistance(
                        ubicacion,
                        punto,
                        DistanceUnits.Kilometers);

                    return (Sucursal: sucursal, Punto: punto, DistanciaKm: distanciaKm);
                })
                .MinBy(resultado => resultado.DistanciaKm);

            MostrarPinUbicacionActual(ubicacion);
            MirarPunto(sucursalCercana.Punto, 1);

            string estadoEntrega;
            string colorFondo;

            if (sucursalCercana.DistanciaKm <= 25)
            {
                estadoEntrega = "Entrega gratis";
                colorFondo = "#DCFCE7";
            }
            else if (sucursalCercana.DistanciaKm <= 100)
            {
                estadoEntrega = "Entrega con costo";
                colorFondo = "#FEF3C7";
            }
            else
            {
                estadoEntrega = "Fuera de cobertura";
                colorFondo = "#FEE2E2";
            }

            mensajeSucursal.Text =
                $"{sucursalCercana.Sucursal.Nombre} - {sucursalCercana.Sucursal.Direccion}";
            mensajeDistancia.Text =
                $"Distancia aproximada: {sucursalCercana.DistanciaKm:F2} km";
            lblCORBERTURA.Text = estadoEntrega;
            mensajeEntregaTarjeta.BackgroundColor = Color.FromArgb(colorFondo);
            mensajeEntregaOverlay.IsVisible = true;
        }

        private void OnCerrarMensajeEntrega(object sender, EventArgs e)
        {
            mensajeEntregaOverlay.IsVisible = false;
        }

        private async void OnMiUbicacionClicked(object sender, EventArgs e)
        {
            Location? ubicacion = await BuscarMiUbicacion();

            if (ubicacion == null)
            {
                await DisplayAlertAsync(
                    "Ubicación",
                    "Revisa el permiso y que el GPS esté activado.",
                    "OK");
                return;
            }

            MostrarPinUbicacionActual(ubicacion);
            MirarPunto(ubicacion, 0.2);
        }
    }
}