using QuinkGest.Controllers;
using QuinkGest.Licences;
using QuinkGest.Models.Database;
using QuinkGest.Tablette.Licence;
using QuinkGest.Tablette.Ui;
using static QuinkGest.Tablette.Vues.Module;

namespace QuinkGest.Tablette.Vues;

/// <summary>Licence du magasin : état, tarifs, demande par WhatsApp et activation par code.</summary>
public class LicenceVue : ContentView
{
    private readonly Action _changee;
    private readonly Label _etat = U.Texte("", 16, null, true);
    private readonly Label _magasin = U.Texte("", 13, Couleurs.TexteSecondaire);
    private readonly Label _numero = U.Texte("", 20, Couleurs.Texte, true);
    private readonly Editor _code = new()
    {
        Placeholder = "Collez ici le message reçu, en entier", PlaceholderColor = Couleurs.TexteDiscret, TextColor = Couleurs.Texte,
        FontSize = Ecran.Police(13), HeightRequest = 110, BackgroundColor = Colors.Transparent, IsSpellCheckEnabled = false, IsTextPredictionEnabled = false
    };
    private readonly Button _activer;

    public LicenceVue(Action changee)
    {
        _changee = changee;
        _activer = U.Bouton("Activer", async (_, _) => await Activer());

        var numero = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        _numero.VerticalOptions = LayoutOptions.Center;
        numero.Add(_numero, 0);
        numero.Add(U.BoutonSecondaire("Copier", async (_, _) =>
        {
            await Clipboard.Default.SetTextAsync(LicenceAppareil.Etat.Numero);
            await Boites.Message("Licence", "Numéro copié.");
        }), 1);

        var tarifs = new VerticalStackLayout { Spacing = 8 };
        foreach (var f in Tarifs.Toutes)
        {
            var ligne = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            ligne.Add(U.Texte(Tarifs.Libelle(f), 14), 0);
            ligne.Add(U.Texte(Tarifs.PrixAffiche(f), 14, Couleurs.Texte, true), 1);
            tarifs.Children.Add(ligne);
        }
        tarifs.Children.Add(U.KpiDetail("Une licence par magasin, valable sur tous ses téléphones et tablettes."));
        tarifs.Children.Add(U.Bouton("Demander par WhatsApp", async (_, _) => await Demander()));
        tarifs.Children.Add(U.Texte(Vendeur.Contact, 12, Couleurs.TexteSecondaire));

        var cadreCode = new Border
        {
            BackgroundColor = Couleurs.Surface, Stroke = Couleurs.BordureForte, StrokeThickness = 1, Padding = new Thickness(8, 0),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 }, Content = _code
        };
        var boutons = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) } };
        boutons.Add(U.BoutonSecondaire("Coller", async (_, _) => _code.Text = await Clipboard.Default.GetTextAsync() ?? _code.Text), 0);
        boutons.Add(_activer, 1);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = Marges, Spacing = Ecran.Selon(14, 8), MaximumWidthRequest = 760,
                Children =
                {
                    Entete("Licence", "Activation de QuinkGest pour votre magasin."),
                    U.Carte(new VerticalStackLayout { Spacing = 4, Children = { _etat, _magasin } }),
                    U.Groupe("Numéro à communiquer", numero),
                    U.Groupe("Activer avec un code", new VerticalStackLayout { Spacing = 8, Children = { cadreCode, boutons } }),
                    U.Groupe("Tarifs", tarifs)
                }
            }
        };
        Afficher();
    }

    private void Afficher()
    {
        var e = LicenceAppareil.Etat;
        _etat.Text = e.Resume;
        _etat.TextColor = e.Statut == StatutLicence.Expiree ? Couleurs.Danger : e.FinProche ? Couleurs.Avertissement
            : e.Statut == StatutLicence.Essai ? Couleurs.Primaire : Couleurs.Succes;
        _magasin.Text = e.Magasin is { } m ? $"Magasin : {m}"
            : e.PermetEcriture ? "Toutes les fonctionnalités sont disponibles pendant l'essai."
            : "Vos données sont conservées. Activez la licence pour enregistrer à nouveau.";
        _numero.Text = e.Numero;
    }

    private async Task Demander()
    {
        var parametres = await Boites.Base(new ParametreController().ChargerParametres);
        var nom = LicenceAppareil.Etat.Magasin ?? parametres?.NomCommerce;
        if (nom == "QuinkGest") nom = null; // valeur d'origine : le magasin n'a pas encore été nommé
        var message = DemandeLicence.Composer(LicenceAppareil.Etat.Numero, nom, LicenceAppareil.Etat.Fin);
        await Clipboard.Default.SetTextAsync(message);
        try
        {
            if (await Launcher.Default.OpenAsync($"https://wa.me/{Vendeur.WhatsApp}?text={Uri.EscapeDataString(message)}")) return;
        }
        catch (Exception) { /* aucune application pour ouvrir le lien : le message est déjà copié */ }
        await Boites.Message("WhatsApp indisponible", $"Le message est copié. Envoyez-le à {Vendeur.Contact}.");
    }

    private async Task Activer()
    {
        var saisie = _code.Text;
        _activer.IsEnabled = false;
        try
        {
            var examen = await Boites.Base(() => LicenceAppareil.Gestion.Examiner(saisie));
            if (examen == null) return;
            if (examen.Code == null)
            {
                await Boites.Message("Activation impossible", examen.Refus!);
                return;
            }
            if (examen.AutreMagasin && !await Boites.Confirmer(
                    $"Ce code appartient au magasin « {examen.Code.Magasin} ». Rattacher cet appareil à ce magasin ?")) return;

            var resultat = await Boites.Base(() =>
            {
                var r = LicenceAppareil.Gestion.Activer(saisie);
                if (r.succes && DatabaseHelper.EstLocale)
                {
                    // Le nom signé dans le code devient celui du commerce (jamais dans la base partagée du PC).
                    var c = new ParametreController();
                    var p = c.ChargerParametres();
                    p.NomCommerce = examen.Code.Magasin;
                    c.EnregistrerParametres(p);
                }
                return r;
            });
            if (resultat.message == null) return;
            if (resultat.succes) _code.Text = "";
            Afficher();
            _changee();
            await Boites.Message(resultat.succes ? "Licence activée" : "Activation impossible", resultat.message);
        }
        finally
        {
            _activer.IsEnabled = true;
        }
    }
}
