using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace TPSStudios;

/// <summary>
/// Accueil moderne : barre de navigation à gauche, en-tête de bienvenue, grande bannière des derniers mods
/// (qui défile toute seule), rangée « Continuer à jouer », et à droite profil, actualités, amis, Discord.
/// </summary>
internal partial class Fenetre
{
	private Rectangle rRail;

	private Rectangle rEnTeteA;

	private Rectangle rHero;

	private Rectangle rToutVoir;

	private readonly List<Projet> heroProjets = new List<Projet>();

	private int heroIdx;

	private int heroPrec = -1;

	private double heroFondu = 1.0;

	private Timer tHero;

	private Timer tHeroFondu;

	private DateTime heroDepuis = DateTime.Now;

	private readonly List<KeyValuePair<Rectangle, Projet>> rContinuer = new List<KeyValuePair<Rectangle, Projet>>();

	private bool continuerHistorique;

	private int survolAccueil = -2;

	private static readonly Font fBonjour = new Font("Segoe UI Semibold", Zx.P(24f));

	private static readonly Font fBonjourSous = new Font("Segoe UI", Zx.P(11f));

	private static readonly Font fAccHeroTitre = new Font("Segoe UI Semibold", Zx.P(28f));

	private static readonly Font fAccHeroSous = new Font("Segoe UI", Zx.P(11.5f));

	private static readonly Font fAccHeroPetit = new Font("Segoe UI Semibold", Zx.P(8.5f));

	private static readonly Font fSection = new Font("Segoe UI Semibold", Zx.P(14f));

	private static readonly Font fCarteNom = new Font("Segoe UI Semibold", Zx.P(10.5f));

	private static readonly Font fCarteSous = new Font("Segoe UI", Zx.P(8.5f));

	/// <summary>Mise en page de l'accueil moderne.</summary>
	private void DisposerAccueilModerne()
	{
		// rien ne défile sur l'accueil : pas de barre de défilement
		if (pAccueil.AutoScroll)
		{
			pAccueil.AutoScroll = false;
			pAccueil.AutoScrollMinSize = Size.Empty;
		}
		int width = pAccueil.ClientSize.Width;
		int height = pAccueil.ClientSize.Height;
		// la barre de navigation est commune (NavRail, hors de la page)
		int R = 0;
		rRail = Rectangle.Empty;
		ThemeBase.Tuiles = new Rectangle[0];
		etatsTuiles = new int[0];
		int marge = Zx.P(40);
		int xMain = R + marge;
		int mainW = Math.Max(Zx.P(300), width - xMain - marge);
		CalculerMajAccueil();
		bool flag0 = MajAAfficher || Opt("alerte").Length > 0 || Maintenance;
		// en-tête : bienvenue à gauche ; cloche et profil (compact) à droite
		int lp = Math.Min(Zx.P(240), mainW / 3);
		// sous les boutons de la fenêtre (réduire / agrandir / fermer), qui occupent le haut à droite
		int yTete = Zx.P(44);
		rProfil = new Rectangle(xMain + mainW - lp, yTete, lp, Zx.P(56));
		rCloche = new Rectangle(rProfil.X - Zx.P(56), yTete + Zx.P(6), Zx.P(44), Zx.P(44));
		rEnTeteA = new Rectangle(xMain, yTete - Zx.P(4), Math.Max(Zx.P(200), rCloche.X - Zx.P(16) - xMain), Zx.P(64));
		rHorloge = rEnTeteA;
		int y0 = Zx.P(124);
		rBandeau = new Rectangle(xMain, y0, mainW, Zx.P(36));
		rMajA = (MajAAfficher ? new Rectangle(xMain, y0 - Zx.P(4), mainW, Zx.P(48)) : Rectangle.Empty);
		if (flag0)
		{
			y0 += Zx.P(60);
		}
		// cartes « Continuer à jouer » : zone image au format 16:9 des couvertures (elles remplissent la case)
		int nC = ((mainW >= Zx.P(1150)) ? 5 : ((mainW >= Zx.P(760)) ? 4 : 3));
		int gap = Zx.P(18);
		int cw = (mainW - (nC - 1) * gap) / nC;
		int ch = (cw - Zx.P(12)) * 9 / 16 + Zx.P(64);
		// grande bannière (nouveaux mods et actualités du site) : la place qui reste au-dessus des cartes
		int hHero = Math.Max(Zx.P(220), Math.Min((int)((double)mainW * 0.40), height - y0 - Zx.P(66) - ch - Zx.P(28)));
		rHero = new Rectangle(xMain, y0, mainW, hHero);
		ChoisirProjetsAccueil();
		int yT = rHero.Bottom + Zx.P(26);
		Size st = Lang.MeasureText("Tout voir  ›", fCarteSous);
		rToutVoir = new Rectangle(xMain + mainW - st.Width - Zx.P(4), yT + Zx.P(6), st.Width + Zx.P(8), st.Height + Zx.P(6));
		int yC = yT + Zx.P(40);
		ch = Math.Max(Zx.P(90), Math.Min(ch, height - yC - Zx.P(28)));
		rContinuer.Clear();
		// dernière case : la communauté (photos et vidéos des joueurs)
		rCommu = Social.Actif ? new Rectangle(xMain + (nC - 1) * (cw + gap), yC, cw, ch) : Rectangle.Empty;
		List<Projet> cont = ProjetsContinuer(Social.Actif ? (nC - 1) : nC);
		for (int j = 0; j < cont.Count; j++)
		{
			rContinuer.Add(new KeyValuePair<Rectangle, Projet>(new Rectangle(xMain + j * (cw + gap), yC, cw, ch), cont[j]));
		}
		// plus de colonne de droite : actualités dans la bannière, amis / Discord / musique dans le menu
		rCarte = Rectangle.Empty;
		rInfos = Rectangle.Empty;
		rPilule = Rectangle.Empty;
		rDiscord = Rectangle.Empty;
		rAmisA = Rectangle.Empty;
		rMusique = Rectangle.Empty;
		ThemeBase.Cartes = new Rectangle[1] { rProfil };
		ThemeBase.ZoneLibre = Rectangle.Empty;
		DemarrerDefilementHero();
		DemarrerMesh();
		pAccueil.Invalidate();
	}

	private Timer tMesh;

	private System.Diagnostics.Stopwatch swMesh;

	/// <summary>
	/// Anime le fond mesh (~30 images/s) quand l'accueil ou la page Jeux est affiché sans thème de fête,
	/// fenêtre active, sans transition ni page par-dessus. Ailleurs le fond reste figé (aucun coût).
	/// </summary>
	private void DemarrerMesh()
	{
		// le fond reste fixe : l'animer obligeait à redessiner toute la page 15 fois par seconde,
		// ce qui ralentissait la navigation et les animations sur les grands écrans
		if (tMesh != null || Config.Lire("fond_anime") != "1")
		{
			return;
		}
		swMesh = System.Diagnostics.Stopwatch.StartNew();
		long dernier = 0L;
		tMesh = new Timer();
		// le fond bouge très lentement : 15 images/s suffisent à l'œil et laissent toute la puissance
		// aux animations, survols et transitions (60 images/s et plus)
		tMesh.Interval = 66;
		tMesh.Tick += delegate
		{
			long ms = swMesh.ElapsedMilliseconds;
			double dt = Math.Min(0.1, (double)(ms - dernier) / 1000.0);
			dernier = ms;
			if (!FondAnime.Mesh || !Fluide || ModeCapture || !base.Visible || base.WindowState == FormWindowState.Minimized || couches.Count > 0 || enTransition || Form.ActiveForm != this || (page != null && page.Visible))
			{
				return;
			}
			PanelFond p = PanelVisible();
			// accueil et Jeux : sauf thème de fête (qui a son propre ciel) ; bibliothèque et liste des mods : toujours
			if (p == pAccueil || p == pJeux || p == pBiblio)
			{
				fond.TempsMesh += dt;
				// seule la page est redessinée (pas ses éléments) : le fond bouge assez lentement pour rester raccord
				p.Invalidate(invalidateChildren: false);
				barreTitre?.Invalidate();
			}
		};
		tMesh.Start();
	}

	private NavRail rail;

	/// <summary>Le menu de gauche et, à sa droite, la zone des pages : toute la hauteur de la fenêtre.</summary>
	private void PlacerMenuEtPage()
	{
		if (rail == null || zone == null || base.WindowState == FormWindowState.Minimized)
		{
			return;
		}
		int lr = LargeurMenu;
		Rectangle rr = new Rectangle(0, 0, rail.Width, base.ClientSize.Height);
		Rectangle rz = new Rectangle(lr, 0, Math.Max(1, base.ClientSize.Width - lr), base.ClientSize.Height);
		if (rail.Bounds != rr)
		{
			rail.Bounds = rr;
		}
		if (zone.Bounds != rz)
		{
			zone.Bounds = rz;
		}
	}

	/// <summary>Largeur du menu latéral (0 s'il est caché).</summary>
	internal int LargeurMenu => (rail != null) ? rail.Width : 0;

	/// <summary>Place disponible pour une page intégrée (Réglages, Profil…) : à droite du menu.</summary>
	internal Size TailleHote => new Size(Math.Max(Zx.P(600), base.ClientSize.Width - LargeurMenu), base.ClientSize.Height);

	/// <summary>Action à faire une fois les pages intégrées fermées (clic dans le menu pendant qu'une page est ouverte).</summary>
	private Action apresCouches;

	/// <summary>Type de la page intégrée affichée (null si aucune).</summary>
	private Type CoucheOuverte()
	{
		if (couches.Count == 0)
		{
			return null;
		}
		foreach (Control ctl in couches[couches.Count - 1].Controls)
		{
			if (ctl is Form)
			{
				return ctl.GetType();
			}
		}
		return null;
	}

	/// <summary>Navigation depuis le menu : si une page intégrée est ouverte, on la ferme d'abord, puis on y va.</summary>
	private void Naviguer(Action a, Type pageCible = null)
	{
		if (couches.Count == 0)
		{
			a();
			return;
		}
		if (pageCible != null && CoucheOuverte() == pageCible)
		{
			return;
		}
		apresCouches = a;
		foreach (PanelFond c in couches.ToArray())
		{
			foreach (Control ctl in c.Controls)
			{
				if (ctl is Form fm && !fm.IsDisposed && fm.DialogResult == DialogResult.None)
				{
					fm.DialogResult = DialogResult.Cancel;
				}
			}
		}
	}

	/// <summary>Fiche d'un jeu (bande-annonce, photos, infos, Jouer) : jamais la liste des mods.</summary>
	private void OuvrirFicheJeu(string jid)
	{
		jeuId = jid;
		Config.Ecrire("jeu", jid);
		filtre = 0;
		categorie = "";
		if (vue == Vue.Biblio)
		{
			if (ongletB == 1)
			{
				BasculerMods(versMods: false);
			}
			else
			{
				RemplirBiblio();
				pBiblio.Invalidate();
			}
		}
		else
		{
			ongletB = 0;
			ShowVue(Vue.Biblio);
		}
		rail?.Invalidate();
	}

	/// <summary>Liste des mods (page Mods / Bibliothèque) avec le filtre voulu : 0 tous les mods, 1 mods téléchargés.</summary>
	private void AllerListeMods(int f)
	{
		bool deja = vue == Vue.Biblio && ongletB == 1;
		bool change = filtre != f || couvercle != null;
		int ancien = filtre;
		if (deja)
		{
			// Bibliothèque ↔ Mods : même page, autre liste ; même transition que entre les menus
			Bitmap avant = null;
			if (change && couches.Count == 0 && !enTransition && Animer())
			{
				try
				{
					avant = Figer();
				}
				catch
				{
					avant = null;
				}
			}
			filtre = f;
			categorie = "";
			RemplirBiblio();
			pBiblio.Invalidate();
			if (avant != null)
			{
				Transition(avant, (f == 1 && ancien != 1) ? StyleTrans.Monte : StyleTrans.Descend);
			}
			RetirerCouvercle();
			rail?.Invalidate();
			return;
		}
		filtre = f;
		categorie = "";
		if (vue == Vue.Biblio)
		{
			BasculerMods(versMods: true);
		}
		else
		{
			ongletB = 1;
			ShowVue(Vue.Biblio);
		}
		rail?.Invalidate();
	}

	private bool PageListe => couches.Count == 0 && vue == Vue.Biblio && ongletB == 1;

	private int nbNonLus;

	private readonly Dictionary<string, long> messagesVus = new Dictionary<string, long>();

	private Timer tMessages;

	private bool premiereLecture = true;

	/// <summary>
	/// Toutes les 30 s : messages non lus des amis (pastille sur « Amis » dans le menu) et notification
	/// à l'arrivée d'un nouveau message ou d'une invitation à jouer.
	/// </summary>
	private void DemarrerMessages()
	{
		FenAmis.ModsInvitables = delegate
		{
			List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
			if (cat == null)
			{
				return l;
			}
			string omsi = null;
			try
			{
				omsi = Omsi.DetecteOmsi();
			}
			catch
			{
			}
			foreach (Projet p in cat.Projets)
			{
				if (p.Installable && p.StatutEffectif != "masque" && omsi != null && Omsi.Installee(p, omsi) != null)
				{
					l.Add(new KeyValuePair<string, string>(p.Id, p.Nom));
				}
			}
			return l;
		};
		FenAmis.NomMod = (string id) => (cat != null) ? cat.Projets.Find((Projet p) => p.Id == id)?.Nom : null;
		if (tMessages != null || ModeCapture)
		{
			return;
		}
		tMessages = new Timer();
		tMessages.Interval = 30000;
		tMessages.Tick += delegate
		{
			VerifierMessages();
		};
		tMessages.Start();
		VerifierMessages();
	}

	private void VerifierMessages()
	{
		if (!Social.Actif || Social.MonId.Length == 0)
		{
			return;
		}
		System.Threading.Thread th = new System.Threading.Thread((System.Threading.ThreadStart)delegate
		{
			List<Social.NonLu> l = Social.NonLus();
			Sur(delegate
			{
				int total = 0;
				foreach (Social.NonLu n in l)
				{
					total += n.N;
					messagesVus.TryGetValue(n.Id, out var vu);
					if (n.Dernier > vu)
					{
						messagesVus[n.Id] = n.Dernier;
						if (!premiereLecture && CoucheOuverte() != typeof(FenAmis))
						{
							Toast((n.Invitations > 0) ? ("🎮  " + n.Pseudo + Lang.T(" vous invite à jouer : ouvrez Amis")) : ("💬  " + Lang.T("Nouveau message de ") + n.Pseudo), C.Bleu, 6000);
						}
					}
				}
				premiereLecture = false;
				if (total != nbNonLus)
				{
					nbNonLus = total;
					rail?.Invalidate();
				}
			});
		});
		th.IsBackground = true;
		th.Start();
	}

	/// <summary>Éléments du menu latéral (selon les droits et les options du catalogue).</summary>
	private void MajRail()
	{
		if (rail == null)
		{
			return;
		}
		List<NavRail.Element> l = new List<NavRail.Element>();
		l.Add(new NavRail.Element
		{
			Glyphe = "\ue80f",
			Libelle = "Accueil",
			Action = delegate
			{
				Naviguer(delegate
				{
					ShowVue(Vue.Accueil);
				});
			},
			Actif = () => couches.Count == 0 && vue == Vue.Accueil
		});
		l.Add(new NavRail.Element
		{
			Glyphe = "\ue7fc",
			Libelle = "Jeux",
			Bulle = "Vos jeux et leurs informations",
			Action = delegate
			{
				Naviguer(delegate
				{
					ShowVue(Vue.Jeux);
				});
			},
			Actif = () => couches.Count == 0 && (vue == Vue.Jeux || (vue == Vue.Biblio && ongletB == 0))
		});
		l.Add(new NavRail.Element
		{
			Glyphe = "\ue8f1",
			Libelle = "Bibliothèque",
			Bulle = "Vos mods téléchargés",
			Action = delegate
			{
				Naviguer(delegate
				{
					AllerListeMods(1);
				});
			},
			Actif = () => PageListe && filtre == 1
		});
		l.Add(new NavRail.Element
		{
			Glyphe = "\ue74c",
			Libelle = "Mods",
			Bulle = "Tous les mods à télécharger",
			Action = delegate
			{
				Naviguer(delegate
				{
					AllerListeMods(0);
				});
			},
			Actif = () => (PageListe && filtre != 1) || (couches.Count == 0 && vue == Vue.Projet)
		});
		if (Opt("boutique") != "0")
		{
			l.Add(new NavRail.Element
			{
				Glyphe = "\ue719",
				Libelle = "Boutique",
				Bulle = "DLC et cosmétiques TPS Groupe",
				Action = delegate
				{
					Naviguer(Boutique, typeof(FenBoutique));
				},
				Actif = () => CoucheOuverte() == typeof(FenBoutique)
			});
		}
		l.Add(new NavRail.Element
		{
			Glyphe = "\ue716",
			Libelle = "Amis",
			Bulle = "Vos amis TPS Groupe",
			Action = delegate
			{
				Naviguer(OuvrirAmis, typeof(FenAmis));
			},
			Actif = () => CoucheOuverte() == typeof(FenAmis),
			Badge = () => nbNonLus
		});
		if (Social.Actif)
		{
			l.Add(new NavRail.Element
			{
				Glyphe = "",
				Libelle = "Communauté",
				Bulle = "Photos et vidéos des joueurs",
				Action = delegate
				{
					Naviguer(OuvrirPartage, typeof(FenPartage));
				},
				Actif = () => CoucheOuverte() == typeof(FenPartage),
				Badge = () => commuAttente
			});
		}
		l.Add(new NavRail.Element
		{
			Glyphe = "\ue713",
			Libelle = "Réglages",
			Bulle = "Affichage, mises à jour, dossiers, Discord",
			Action = delegate
			{
				Naviguer(Parametres, typeof(FenParametres));
			},
			Actif = () => CoucheOuverte() == typeof(FenParametres)
		});
		if (Comptes.EstAdmin)
		{
			l.Add(new NavRail.Element
			{
				Glyphe = "\ue7ef",
				Libelle = "Admin",
				Bulle = "Pages du catalogue",
				Action = delegate
				{
					Naviguer(Admin, typeof(FenAdmin));
				},
				Actif = () => CoucheOuverte() == typeof(FenAdmin)
			});
		}
		l.Add(new NavRail.Element
		{
			Glyphe = "\ue8bd",
			Libelle = "Discord",
			Bulle = "Rejoindre le Discord TPS Groupe",
			EnBas = true,
			Action = delegate
			{
				OuvrirDiscord();
			}
		});
		l.Add(new NavRail.Element
		{
			Glyphe = "\ue8d6",
			Libelle = "Musique",
			Bulle = "",
			EnBas = true,
			Action = delegate
			{
				Musique.AfficherLecteur();
			}
		});
		l.Add(new NavRail.Element
		{
			Glyphe = "\ue7e8",
			Libelle = "Quitter",
			Bulle = "Fermer le lanceur",
			EnBas = true,
			Action = delegate
			{
				Quitter();
			}
		});
		rail.Definir(l);
		DemarrerMessages();
	}

	/// <summary>Les derniers mods publiés, pour la bannière.</summary>
	private void ChoisirProjetsAccueil()
	{
		Projet ancien = ((heroIdx >= 0 && heroIdx < heroProjets.Count) ? heroProjets[heroIdx] : null);
		bool surTeaser = teaserVu && TeaserActif && heroIdx == heroProjets.Count;
		heroProjets.Clear();
		if (cat == null)
		{
			return;
		}
		List<Projet> l = cat.Projets.FindAll((Projet p) => p.StatutEffectif != "masque" && p.Installable);
		l.Sort((Projet a, Projet b) => DateMod(b).CompareTo(DateMod(a)));
		for (int i = 0; i < l.Count && heroProjets.Count < 3; i++)
		{
			heroProjets.Add(l[i]);
		}
		heroIdx = ((ancien != null) ? Math.Max(0, heroProjets.FindIndex((Projet p) => p.Id == ancien.Id)) : 0);
		// le teaser (vidéo à venir) passe en premier à l'ouverture du lanceur
		if (TeaserActif && (surTeaser || !teaserVu))
		{
			teaserVu = true;
			heroIdx = heroProjets.Count;
			heroDepuis = DateTime.Now;   // il reste affiché le temps normal avant de passer à la diapo suivante
		}
	}

	/// <summary>« Continuer à jouer » : les derniers mods joués, sinon ceux installés, sinon les nouveautés.</summary>
	private List<Projet> ProjetsContinuer(int n)
	{
		List<Projet> res = new List<Projet>();
		continuerHistorique = false;
		if (cat == null)
		{
			return res;
		}
		Compte actif = Comptes.Actif;
		if (actif != null && actif.Dernier.Count > 0)
		{
			List<KeyValuePair<string, DateTime>> joues = new List<KeyValuePair<string, DateTime>>();
			foreach (KeyValuePair<string, string> item in actif.Dernier)
			{
				if (DateTime.TryParse(item.Value, out var d))
				{
					joues.Add(new KeyValuePair<string, DateTime>(item.Key, d));
				}
			}
			joues.Sort((KeyValuePair<string, DateTime> a, KeyValuePair<string, DateTime> b) => b.Value.CompareTo(a.Value));
			foreach (KeyValuePair<string, DateTime> j in joues)
			{
				Projet p = cat.Projets.Find((Projet x) => x.Id == j.Key);
				if (p != null && res.Count < n && !res.Contains(p))
				{
					res.Add(p);
				}
			}
			continuerHistorique = res.Count > 0;
		}
		string omsi = null;
		try
		{
			omsi = Omsi.DetecteOmsi();
		}
		catch
		{
		}
		foreach (Projet p2 in cat.Projets)
		{
			if (res.Count >= n)
			{
				break;
			}
			if (!res.Contains(p2) && p2.Installable && p2.StatutEffectif != "masque" && omsi != null && Omsi.Installee(p2, omsi) != null)
			{
				res.Add(p2);
			}
		}
		foreach (Projet p3 in heroProjets)
		{
			if (res.Count >= n)
			{
				break;
			}
			if (!res.Contains(p3))
			{
				res.Add(p3);
			}
		}
		return res;
	}

	private void DemarrerDefilementHero()
	{
		if (tHero == null)
		{
			tHero = new Timer();
			tHero.Interval = 1000;
			tHero.Tick += delegate
			{
				if (NbHero < 2 || !pAccueil.Visible || couches.Count > 0 || survolAccueil == -1 || (DateTime.Now - heroDepuis).TotalSeconds < 8.0)
				{
					return;
				}
				AllerHero((heroIdx + 1) % NbHero);
			};
			tHero.Start();
		}
	}

	/// <summary>Sens du glissement de la bannière : vers la gauche (diapo suivante) ou la droite (précédente).</summary>
	private bool heroVersGauche = true;

	private readonly Stopwatch heroChrono = new Stopwatch();

	private const double HeroDuree = 560.0;

	private void AllerHero(int i)
	{
		if (i == heroIdx || i < 0 || i >= NbHero)
		{
			return;
		}
		// diapo suivante (y compris le retour au début en défilement auto) : vers la gauche
		heroVersGauche = i > heroIdx || (heroIdx == NbHero - 1 && i == 0 && NbHero > 2);
		heroPrec = heroIdx;
		heroIdx = i;
		heroDepuis = DateTime.Now;
		heroFondu = 0.0;
		Rectangle zoneH = Rectangle.Inflate(rHero, Zx.P(4), Zx.P(4));
		if (!Fluide)
		{
			heroFondu = 1.0;
			pAccueil.Invalidate(zoneH);
			return;
		}
		Slide(heroIdx);   // préparée avant le premier pas : pas d'à-coup au départ
		if (tHeroFondu == null)
		{
			tHeroFondu = new Timer();
			tHeroFondu.Interval = 10;
			tHeroFondu.Tick += delegate
			{
				heroFondu = Math.Min(1.0, heroChrono.Elapsed.TotalMilliseconds / HeroDuree);
				pAccueil.Invalidate(Rectangle.Inflate(rHero, Zx.P(4), Zx.P(4)));
				if (heroFondu >= 1.0)
				{
					tHeroFondu.Stop();
					heroChrono.Reset();
				}
			};
		}
		heroChrono.Restart();
		tHeroFondu.Start();
	}

	/// <summary>Image de la bannière : la première capture de la galerie (grande, sans texte incrusté), sinon l'image du mod.</summary>
	private Image ImageHeroAcc(Projet p)
	{
		if (p == null)
		{
			return null;
		}
		if (galImages.TryGetValue(p.Id, out var l) && l != null)
		{
			foreach (Image im in l)
			{
				if (im != null)
				{
					return im;
				}
			}
		}
		else if (p.Galerie.Count > 0)
		{
			ChargerGalerie(p);
		}
		// image déjà chargée en mémoire (jamais relue sur le disque pendant la peinture)
		return images.TryGetValue(p.Id, out var img) ? img : null;
	}

	/// <summary>Articles du site affichés dans la bannière (2 au plus), après les nouveaux mods.</summary>
	/// <summary>Teaser réglé dans Admin › Accueil (vidéo à venir) : première diapo de la bannière.</summary>
	private Diapo teaserDiapo;

	private string teaserCle = "";

	private bool teaserVu;

	private bool TeaserActif
	{
		get
		{
			string v = Opt("teaser_video");
			return v.Length > 0 && Web.UrlSure(v);
		}
	}

	private Diapo Teaser()
	{
		if (!TeaserActif)
		{
			teaserDiapo = null;
			return null;
		}
		string video = Opt("teaser_video");
		string titre = (Opt("teaser_titre").Length > 0) ? Opt("teaser_titre") : "Bientôt";
		string cle = video + "|" + titre + "|" + Opt("teaser_sous") + "|" + Opt("teaser_tag") + "|" + Opt("teaser_image");
		if (teaserDiapo == null || cle != teaserCle)
		{
			teaserCle = cle;
			teaserDiapo = new Diapo
			{
				Tag = ((Opt("teaser_tag").Length > 0) ? Opt("teaser_tag") : "BIENTÔT"),
				Titre = titre,
				Sous = Opt("teaser_sous"),
				Detail = Opt("teaser_detail"),
				Libelle = "▶  Voir le teaser",
				Couleur = C.Orange,
				Ouvrir = delegate
				{
					using FenVideo f = new FenVideo(titre, video);
					f.Afficher(this);
				}
			};
		}
		string img = Opt("teaser_image");
		teaserDiapo.Img = (img.Length > 0 && Web.UrlSure(img)) ? ImageWeb(img, pAccueil) : null;
		return teaserDiapo;
	}

	private List<Diapo> NewsHero()
	{
		List<Diapo> l = new List<Diapo>();
		Diapo t = Teaser();
		if (t != null)
		{
			l.Add(t);
		}
		foreach (Diapo d in diapos)
		{
			if (d.Lien.Length > 0 && l.Count < ((t != null) ? 3 : 2))
			{
				l.Add(d);
			}
		}
		return l;
	}

	private int NbHero => heroProjets.Count + NewsHero().Count;

	private Projet HeroCourant => (heroIdx >= 0 && heroIdx < heroProjets.Count) ? heroProjets[heroIdx] : null;

	private Diapo NewsCourante
	{
		get
		{
			int k = heroIdx - heroProjets.Count;
			List<Diapo> l = NewsHero();
			return (k >= 0 && k < l.Count) ? l[k] : null;
		}
	}

	/// <summary>Zone cliquable de l'accueil moderne sous la souris : -1 bannière, 0..n carte, 100+i point de la bannière, 200 « Tout voir », -2 rien.</summary>
	private int ZoneAccueil(Point p)
	{
		int nh = NbHero;
		for (int i = 0; i < nh && nh > 1; i++)
		{
			if (Rectangle.Inflate(PointHero(i), Zx.P(5), Zx.P(6)).Contains(p))
			{
				return 100 + i;
			}
		}
		if (!rHero.IsEmpty && rHero.Contains(p) && (HeroCourant != null || NewsCourante != null))
		{
			return -1;
		}
		for (int j = 0; j < rContinuer.Count; j++)
		{
			if (rContinuer[j].Key.Contains(p))
			{
				return j;
			}
		}
		if (!rToutVoir.IsEmpty && rToutVoir.Contains(p))
		{
			return 200;
		}
		if (!rCommu.IsEmpty && rCommu.Contains(p))
		{
			return 300;
		}
		return -2;
	}

	private Rectangle PointHero(int i)
	{
		int n = NbHero;
		int d = Zx.P(8);
		int g = Zx.P(8);
		int large = Zx.P(22);
		int total = (n - 1) * (d + g) + large;
		int x = rHero.Right - Zx.P(28) - total;
		for (int k = 0; k < i; k++)
		{
			x += ((k == heroIdx) ? large : d) + g;
		}
		return new Rectangle(x, rHero.Bottom - Zx.P(30), (i == heroIdx) ? large : d, d);
	}

	/// <summary>Souris sur l'accueil moderne : survol et curseur. Vrai si la souris est sur une zone cliquable.</summary>
	private bool SourisAccueil(Point p)
	{
		int z = ZoneAccueil(p);
		if (z != survolAccueil)
		{
			int ancien = survolAccueil;
			survolAccueil = z;
			InvaliderZoneAccueil(ancien);
			InvaliderZoneAccueil(z);
		}
		return z != -2;
	}

	private void InvaliderZoneAccueil(int z)
	{
		if (z == 300)
		{
			pAccueil.Invalidate(Rectangle.Inflate(rCommu, Zx.P(8), Zx.P(8)));
		}
		else if (z == -1 || (z >= 100 && z < 200))
		{
			pAccueil.Invalidate(Rectangle.Inflate(rHero, Zx.P(6), Zx.P(6)));
		}
		else if (z >= 0 && z < rContinuer.Count)
		{
			pAccueil.Invalidate(Rectangle.Inflate(rContinuer[z].Key, Zx.P(8), Zx.P(8)));
		}
		else if (z == 200)
		{
			pAccueil.Invalidate(Rectangle.Inflate(rToutVoir, Zx.P(4), Zx.P(4)));
		}
	}

	/// <summary>Clic sur l'accueil moderne. Vrai si le clic a été traité.</summary>
	private bool ClicAccueil(Point p)
	{
		int z = ZoneAccueil(p);
		if (z == -2)
		{
			return false;
		}
		Sons.Clic();
		if (z >= 100 && z < 200)
		{
			AllerHero(z - 100);
		}
		else if (z == 200)
		{
			ShowVue(Vue.Biblio);
		}
		else if (z == 300)
		{
			OuvrirPartage();
		}
		else if (z == -1 && NewsCourante != null)
		{
			NewsCourante.Ouvrir?.Invoke();
		}
		else
		{
			Projet pr = ((z == -1) ? HeroCourant : rContinuer[z].Value);
			if (pr != null)
			{
				Choisir(pr);
				ShowVue(Vue.Projet);
			}
		}
		return true;
	}

	private void PeindreRailFond(Graphics g)
	{
		if (rRail.IsEmpty)
		{
			return;
		}
		using (SolidBrush b = new SolidBrush(Color.FromArgb(150, 6, 8, 20)))
		{
			g.FillRectangle(b, rRail);
		}
		using (Pen p = new Pen(Color.FromArgb(22, 255, 255, 255)))
		{
			g.DrawLine(p, rRail.Right - 1, 0, rRail.Right - 1, rRail.Bottom);
		}
		if (logo != null)
		{
			int t = Zx.P(46);
			Rectangle rl = new Rectangle((rRail.Width - t) / 2, Zx.P(24), t, t);
			DessinerArrondi(g, logo, rl, Zx.P(12));
		}
	}

	private void PeindreEnTeteAccueil(Graphics g)
	{
		if (rEnTeteA.IsEmpty)
		{
			return;
		}
		DateTime n = DateTime.Now;
		string salut = ((n.Hour < 5) ? "Bonne nuit" : ((n.Hour < 12) ? "Bonjour" : ((n.Hour < 18) ? "Bon après-midi" : "Bonsoir")));
		Compte a = Comptes.Actif;
		string t = Lang.T(salut) + ((a != null && a.Pseudo.Length > 0) ? (", " + a.Pseudo) : "");
		Lang.DrawText(g, t, fBonjour, new Rectangle(rEnTeteA.X, rEnTeteA.Y, rEnTeteA.Width - Zx.P(60), Zx.P(40)), C.Texte, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
		CultureInfo ci;
		try
		{
			ci = CultureInfo.GetCultureInfo(Lang.Code);
		}
		catch
		{
			ci = CultureInfo.GetCultureInfo("fr-FR");
		}
		string jour = n.ToString("dddd d MMMM", ci);
		if (jour.Length > 0)
		{
			jour = char.ToUpper(jour[0]) + jour.Substring(1);
		}
		Lang.DrawText(g, jour + "   ·   " + n.ToString("HH:mm:ss"), fBonjourSous, new Point(rEnTeteA.X + Zx.P(2), rEnTeteA.Y + Zx.P(42)), C.Gris, TextFormatFlags.NoPadding);
	}

	/// <summary>Diapos de la bannière déjà dessinées (une image par diapo) : le défilement ne fait que les déplacer.</summary>
	private readonly Dictionary<int, KeyValuePair<string, Bitmap>> slides = new Dictionary<int, KeyValuePair<string, Bitmap>>();

	private Bitmap Slide(int idx)
	{
		if (idx < 0 || idx >= NbHero)
		{
			return null;
		}
		Projet p = (idx < heroProjets.Count) ? heroProjets[idx] : null;
		Diapo dn = null;
		if (p == null)
		{
			int kn = idx - heroProjets.Count;
			List<Diapo> ln = NewsHero();
			dn = (kn >= 0 && kn < ln.Count) ? ln[kn] : null;
		}
		Image im = ((dn != null) ? dn.Img : ImageHeroAcc(p));
		string cle = rHero.Width + "x" + rHero.Height + "|" + ((p != null) ? (p.Id + p.Nom + p.SousTitre + p.Version) : ((dn != null) ? dn.Titre : "")) + "|" + ((im != null) ? RuntimeHelpers.GetHashCode(im) : 0) + "|" + Lang.Code;
		if (slides.TryGetValue(idx, out var kv) && kv.Key == cle)
		{
			return kv.Value;
		}
		if (slides.ContainsKey(idx))
		{
			slides[idx].Value?.Dispose();
		}
		Bitmap b = new Bitmap(rHero.Width, rHero.Height, PixelFormat.Format32bppPArgb);
		using (Graphics g = Graphics.FromImage(b))
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
			PeindreSlide(g, new Rectangle(0, 0, rHero.Width, rHero.Height), idx);
		}
		slides[idx] = new KeyValuePair<string, Bitmap>(cle, b);
		return b;
	}

	private void PeindreHero(Graphics g)
	{
		if (rHero.Width < Zx.P(100) || rHero.Height < Zx.P(80))
		{
			return;
		}
		int rayon = Zx.P(18);
		if (NbHero == 0)
		{
			using (GraphicsPath path = Bouton.Rond(rHero, rayon))
			{
				using SolidBrush b0 = new SolidBrush(C.Carte);
				g.FillPath(b0, path);
			}
			Lang.DrawText(g, "Chargement des nouveautés…", fAccHeroSous, rHero, C.Gris, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			return;
		}
		Bitmap cur = null;
		T("h-slide", delegate
		{
			cur = Slide(heroIdx);
		});
		if (heroFondu < 1.0 && heroPrec >= 0 && heroPrec < NbHero && heroPrec != heroIdx)
		{
			// glissement horizontal : l'ancienne diapo part, la nouvelle arrive (sens selon le choix)
			Bitmap prec = Slide(heroPrec);
			double e = heroFondu;
			e = (e < 0.5) ? (4.0 * e * e * e) : (1.0 - Math.Pow(-2.0 * e + 2.0, 3.0) / 2.0);
			int ecart = Zx.P(16);
			int course = rHero.Width + ecart;
			int sens = heroVersGauche ? 1 : -1;
			int off = (int)Math.Round(course * e) * sens;
			GraphicsState st = g.Save();
			g.SetClip(rHero, CombineMode.Intersect);
			g.InterpolationMode = InterpolationMode.NearestNeighbor;
			if (prec != null)
			{
				g.DrawImageUnscaled(prec, rHero.X - off, rHero.Y);
			}
			if (cur != null)
			{
				g.DrawImageUnscaled(cur, rHero.X - off + sens * course, rHero.Y);
			}
			g.Restore(st);
		}
		else if (cur != null)
		{
			T("h-dessin", delegate
			{
				g.DrawImageUnscaled(cur, rHero.X, rHero.Y);
			});
		}
		if (survolAccueil == -1 && heroFondu >= 1.0)
		{
			using GraphicsPath ph = Bouton.Rond(rHero, rayon);
			using SolidBrush bs = new SolidBrush(Color.FromArgb(14, 255, 255, 255));
			g.FillPath(bs, ph);
		}
		// points du défilement
		if (NbHero > 1)
		{
			for (int i = 0; i < NbHero; i++)
			{
				Rectangle rp = PointHero(i);
				using GraphicsPath pp = Bouton.Rond(rp, rp.Height / 2);
				using SolidBrush bp = new SolidBrush((i == heroIdx) ? Color.White : Color.FromArgb((survolAccueil == 100 + i) ? 200 : 110, 255, 255, 255));
				g.FillPath(bp, pp);
			}
		}
	}

	/// <summary>Dessine la diapo n° idx de la bannière (image, voiles, textes, bouton) dans rHero.</summary>
	private void PeindreSlide(Graphics g, Rectangle rHero, int idx)
	{
		Projet p = (idx >= 0 && idx < heroProjets.Count) ? heroProjets[idx] : null;
		Diapo dn = null;
		if (p == null)
		{
			int kn = idx - heroProjets.Count;
			List<Diapo> ln = NewsHero();
			dn = (kn >= 0 && kn < ln.Count) ? ln[kn] : null;
		}
		int rayon = Zx.P(18);
		using (GraphicsPath path = Bouton.Rond(rHero, rayon))
		{
			using SolidBrush b0 = new SolidBrush(C.Carte);
			g.FillPath(b0, path);
		}
		if (p == null && dn == null)
		{
			Lang.DrawText(g, "Chargement des nouveautés…", fAccHeroSous, rHero, C.Gris, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			return;
		}
		Image im = ((dn != null) ? dn.Img : ImageHeroAcc(p));
		if (im != null)
		{
			DessinerArrondi(g, im, rHero, rayon);
		}
		GraphicsState st2 = g.Save();
		using (GraphicsPath pc2 = Bouton.Rond(rHero, rayon))
		{
			g.SetClip(pc2, CombineMode.Intersect);
		}
		// voiles pour la lisibilité du texte : à gauche et en bas
		using (LinearGradientBrush lg = new LinearGradientBrush(new Rectangle(rHero.X - 1, rHero.Y, rHero.Width / 2 + 2, rHero.Height), Color.FromArgb(240, 6, 8, 22), Color.FromArgb(0, 6, 8, 22), 0f))
		{
			g.FillRectangle(lg, rHero.X, rHero.Y, rHero.Width / 2 + 1, rHero.Height);
		}
		using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(rHero.X, rHero.Bottom - rHero.Height / 2 - 1, rHero.Width, rHero.Height / 2 + 2), Color.FromArgb(0, 6, 8, 22), Color.FromArgb(235, 6, 8, 22), 90f))
		{
			g.FillRectangle(lb, rHero.X, rHero.Bottom - rHero.Height / 2, rHero.Width, rHero.Height / 2);
		}
		g.Restore(st2);
		int x = rHero.X + Zx.P(32);
		int largeur = Math.Min(rHero.Width * 55 / 100, Zx.P(560));
		// étiquette
		string etiq = ((dn != null) ? ((dn == teaserDiapo) ? dn.Tag : "ACTUALITÉ") : ((idx == 0) ? "NOUVEAUTÉ" : "À DÉCOUVRIR"));
		Size se = Lang.MeasureText(etiq, fAccHeroPetit);
		Rectangle re = new Rectangle(x, rHero.Y + Zx.P(26), se.Width + Zx.P(20), Zx.P(24));
		using (GraphicsPath pe = Bouton.Rond(re, Zx.P(12)))
		{
			using SolidBrush be = new SolidBrush((idx == 0 || (dn != null && dn == teaserDiapo)) ? C.Orange : Color.FromArgb(120, 90, 110, 230));
			g.FillPath(be, pe);
		}
		Txt.Dessiner(g, etiq, fAccHeroPetit, re, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		// titre, sous-titre, informations
		int yb = rHero.Bottom - Zx.P(34);
		string info = ((dn != null) ? dn.Detail : (Categories.Nom(p.Categorie) + ((p.Version.Length > 0) ? ("  ·  " + p.Version) : "") + "  ·  " + NomJeu(JeuDe(p))));
		Size si = Lang.MeasureText(info, fCarteSous);
		yb -= si.Height;
		Lang.DrawText(g, info, fCarteSous, new Point(x, yb), Color.FromArgb(170, 182, 214), TextFormatFlags.NoPadding);
		string sous = ((dn != null) ? dn.Sous : (p.SousTitre ?? ""));
		if (sous.Length > 0)
		{
			Size ss = Lang.MeasureText(sous, fAccHeroSous, new Size(largeur, Zx.P(60)), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
			int hs = Math.Min(ss.Height, Zx.P(46));
			yb -= hs + Zx.P(8);
			Lang.DrawText(g, sous, fAccHeroSous, new Rectangle(x, yb, largeur, hs), Color.FromArgb(222, 228, 242), TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
		}
		string titre = ((dn != null) ? dn.Titre : p.Nom);
		Size sn = Lang.MeasureText(titre, fAccHeroTitre);
		yb -= sn.Height + Zx.P(4);
		Lang.DrawText(g, titre, fAccHeroTitre, new Rectangle(x, yb, largeur, sn.Height + Zx.P(4)), Color.White, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
		// bouton « Découvrir »
		string bt = ((dn != null) ? ((dn == teaserDiapo) ? dn.Libelle : "Lire  ›") : "Découvrir  ›");
		Size sb = Lang.MeasureText(bt, fCarteNom);
		Rectangle rb = new Rectangle(rHero.Right - Zx.P(32) - sb.Width - Zx.P(36), rHero.Y + Zx.P(24), sb.Width + Zx.P(36), Zx.P(38));
		using (GraphicsPath pb = Bouton.Rond(rb, Zx.P(19)))
		{
			using SolidBrush bb = new SolidBrush(Color.FromArgb(240, 244, 255));
			g.FillPath(bb, pb);
		}
		Txt.Dessiner(g, bt, fCarteNom, rb, Color.FromArgb(14, 18, 40), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}

	private void PeindreContinuer(Graphics g)
	{
		if (rContinuer.Count == 0 || rHero.IsEmpty)
		{
			return;
		}
		int yT = rHero.Bottom + Zx.P(22);
		Lang.DrawText(g, continuerHistorique ? "Continuer à jouer" : "Vos mods", fSection, new Point(rHero.X, yT), C.Texte, TextFormatFlags.NoPadding);
		Lang.DrawText(g, "Tout voir  ›", fCarteSous, new Point(rToutVoir.X + Zx.P(4), rToutVoir.Y + Zx.P(3)), (survolAccueil == 200) ? Color.White : C.Bleu, TextFormatFlags.NoPadding);
		Compte a = Comptes.Actif;
		for (int i = 0; i < rContinuer.Count; i++)
		{
			Rectangle r = rContinuer[i].Key;
			Projet p = rContinuer[i].Value;
			bool sv = survolAccueil == i;
			if (sv)
			{
				r = new Rectangle(r.X, r.Y - Zx.P(3), r.Width, r.Height);
			}
			using (GraphicsPath pc = Bouton.Rond(r, Zx.P(14)))
			{
				using SolidBrush b = new SolidBrush(sv ? C.CarteSurvol : C.Carte);
				g.FillPath(b, pc);
				using Pen pn = new Pen(sv ? Color.FromArgb(120, 150, 170, 255) : Color.FromArgb(28, 255, 255, 255));
				g.DrawPath(pn, pc);
			}
			int hi = Math.Max(Zx.P(40), r.Height - Zx.P(58));
			Rectangle ri = new Rectangle(r.X + Zx.P(6), r.Y + Zx.P(6), r.Width - Zx.P(12), hi - Zx.P(6));
			// une capture du mod (sans logo ni texte incrusté) plutôt que son affiche, qui serait coupée
			Image im = null;
			T("c-img", delegate
			{
				im = ImageHeroAcc(p);
			});
			if (im != null)
			{
				T("c-arrondi", delegate
				{
					DessinerArrondi(g, im, ri, Zx.P(10));
				});
			}
			else
			{
				using GraphicsPath pv = Bouton.Rond(ri, Zx.P(10));
				using SolidBrush bv = new SolidBrush(C.Ligne);
				g.FillPath(bv, pv);
			}
			Lang.DrawText(g, p.Nom, fCarteNom, new Rectangle(r.X + Zx.P(14), r.Y + hi + Zx.P(8), r.Width - Zx.P(28), Zx.P(22)), C.Texte, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
			string sous = Categories.Nom(p.Categorie) + ((p.Version.Length > 0) ? ("  ·  " + p.Version) : "");
			if (continuerHistorique && a != null && a.Dernier.TryGetValue(p.Id, out var dj) && DateTime.TryParse(dj, out var d))
			{
				TimeSpan ec = DateTime.Now - d;
				sous = ((ec.TotalDays < 1.0) ? "Joué aujourd'hui" : ((ec.TotalDays < 2.0) ? "Joué hier" : ("Joué il y a " + (int)ec.TotalDays + " j")));
			}
			Lang.DrawText(g, sous, fCarteSous, new Rectangle(r.X + Zx.P(14), r.Y + hi + Zx.P(30), r.Width - Zx.P(28), Zx.P(18)), C.Gris, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
			if (sv)
			{
				// pastille « ▶ » sur l'image au survol
				int t = Zx.P(42);
				Rectangle rj = new Rectangle(ri.Right - t - Zx.P(10), ri.Bottom - t - Zx.P(10), t, t);
				using SolidBrush bj = new SolidBrush(C.Vert);
				g.FillEllipse(bj, rj);
				Txt.Dessiner(g, "▶", fCarteNom, new Rectangle(rj.X + Zx.P(2), rj.Y, rj.Width, rj.Height), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			}
		}
	}
}
