using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace TPSStudios;

internal class Tuile : Control, ILisse
{
	private Ressort ech = new Ressort
	{
		V = 1f
	};

	private Bitmap tampon;

	private bool appui;

	public string Titre = "";

	public string Sous = "";

	public string Badge = "";

	public string Glyphe = "";

	public string Etiquette = "";

	public string Prix = "";

	public Color BadgeCouleur = C.Gris;

	public Color PrixCouleur = C.Vert;

	public Image Img;

	/// <summary>
	/// Nouveau mod pas encore découvert : la couverture est cachée derrière un rideau sombre portant son nom,
	/// qui s'ouvre au premier survol (une seule fois, Devoile est alors appelé pour s'en souvenir).
	/// </summary>
	public string Rideau = "";

	public Action Devoile;

	private double ouverture;

	private Stopwatch rideauSw;

	private Timer rideauTm;

	private const double RideauDuree = 950.0;

	private static readonly Font fRideau = new Font("Segoe UI Semibold", Zx.P(15f));

	private static readonly Font fRideauP = new Font("Segoe UI Semibold", Zx.P(8f));

	public bool Compacte;

	/// <summary>Bouton de la barre de navigation (accueil) : icône et libellé courts, fond seulement au survol.</summary>
	public bool Rail;

	private static readonly Font fGRail = new Font("Segoe MDL2 Assets", Zx.P(16f));

	private static readonly Font fTRail = new Font("Segoe UI Semibold", Zx.P(8.5f));

	public bool Choisie;

	public bool Inactive;

	private bool survol;

	public string Coin = "";

	/// <summary>Interrupteur du mod en bas à droite (Bibliothèque) : -1 aucun, 0 désactivé, 1 activé. Un clic déclenche ClicCoin.</summary>
	public int Bascule = -1;

	private bool AvecCoin => Coin.Length > 0 || Bascule >= 0;

	private Rectangle zoneCoin;

	private bool survolCoin;

	private static readonly Font fGc = new Font("Segoe MDL2 Assets", Zx.P(10f));

	private Bitmap cacheImg;

	private Image cacheSrc;

	private int cacheW;

	private int cacheH;

	public float Neige;

	public int IndiceDecor = -1;

	public static ThemeBase Decor;

	private bool attente;

	public static Func<bool> NeigeEnChute;

	private PointF onde;

	private float ondeT = -1f;

	private Stopwatch ondeSw;

	private Timer ondeTm;

	private static readonly Font fG = new Font("Segoe MDL2 Assets", Zx.P(22f));

	private static readonly Font fGg = new Font("Segoe MDL2 Assets", Zx.P(40f));

	private static readonly Font fT = new Font("Segoe UI Semibold", Zx.P(12f));

	private float CibleEch
	{
		get
		{
			if (!Inactive)
			{
				if (!appui)
				{
					return 1f;
				}
				return 0.975f;
			}
			return 1f;
		}
	}

	public event EventHandler ClicCoin;

	public static event Action<Tuile> Deneigee;

	private void Anime()
	{
		if (!Fenetre.Fluide)
		{
			ech.V = 1f;
			Invalidate();
		}
		else
		{
			Lisse.Demande(this);
		}
	}

	public bool Pas()
	{
		if (base.IsDisposed)
		{
			return false;
		}
		bool result = ech.Pas(CibleEch, appui ? 0.3f : 0.16f, appui ? 0.55f : 0.7f);
		Invalidate();
		return result;
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		if (appui)
		{
			appui = false;
			Anime();
		}
		base.OnMouseUp(e);
	}

	private void Reconstruire(Rectangle zi)
	{
		if (cacheImg != null)
		{
			cacheImg.Dispose();
		}
		Bitmap image = new Bitmap(Math.Max(1, zi.Width), Math.Max(1, zi.Height), PixelFormat.Format32bppPArgb);
		using (Graphics graphics = Graphics.FromImage(image))
		{
			graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			// Liste des mods : la couverture s'affiche en entier, sur la même image floutée (rien n'est coupé).
			// Le fondu du bas n'est pas figé ici : il suit la couleur de la case (normale ou survolée).
			Fenetre.DessinerAjuste(graphics, Img, new Rectangle(0, 0, zi.Width, zi.Height), 1.0, 90);
		}
		cacheImg = image;
		cacheSrc = Img;
		cacheW = zi.Width;
		cacheH = zi.Height;
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && cacheImg != null)
		{
			cacheImg.Dispose();
			cacheImg = null;
		}
		if (disposing && tampon != null)
		{
			tampon.Dispose();
			tampon = null;
		}
		base.Dispose(disposing);
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		bool flag = AvecCoin && zoneCoin.Contains(e.Location);
		if (flag != survolCoin)
		{
			survolCoin = flag;
			Invalidate();
		}
		base.OnMouseMove(e);
	}

	protected override void OnClick(EventArgs e)
	{
		Sons.Clic();
		if (AvecCoin && zoneCoin.Contains(PointToClient(Cursor.Position)))
		{
			if (this.ClicCoin != null)
			{
				this.ClicCoin(this, e);
			}
		}
		else
		{
			if (attente)
			{
				return;
			}
			bool neige = Neige > 0.25f && Tuile.Deneigee != null;
			if (neige)
			{
				Neige = 0f;
				Invalidate();
				Tuile.Deneigee(this);
			}
			attente = true;
			Stopwatch sw = Stopwatch.StartNew();
			Timer tm = new Timer();
			tm.Interval = 16;
			tm.Tick += delegate
			{
				long elapsedMilliseconds = sw.ElapsedMilliseconds;
				if (elapsedMilliseconds >= (neige ? 160 : 40) && (!neige || elapsedMilliseconds >= 300 || NeigeEnChute == null || !NeigeEnChute()))
				{
					tm.Stop();
					tm.Dispose();
					attente = false;
					if (!base.IsDisposed)
					{
						Cliquer(e);
					}
				}
			};
			tm.Start();
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left && !Inactive)
		{
			appui = true;
			Anime();
			onde = e.Location;
			ondeT = 0f;
			ondeSw = Stopwatch.StartNew();
			if (ondeTm == null)
			{
				ondeTm = new Timer();
				ondeTm.Interval = 15;
				ondeTm.Tick += delegate
				{
					ondeT = (float)((double)ondeSw.ElapsedMilliseconds / 420.0);
					if (ondeT >= 1f)
					{
						ondeT = -1f;
						ondeTm.Stop();
					}
					Invalidate();
				};
				base.Disposed += delegate
				{
					ondeTm.Dispose();
				};
			}
			ondeTm.Start();
			Invalidate();
		}
		base.OnMouseDown(e);
	}

	private void DessinerOnde(Graphics g, GraphicsPath p)
	{
		if (ondeT < 0f)
		{
			return;
		}
		float num = 1f - (1f - ondeT) * (1f - ondeT) * (1f - ondeT);
		float num2 = (float)Math.Sqrt(base.Width * base.Width + base.Height * base.Height) * 1.05f * num;
		if (num2 < 3f)
		{
			return;
		}
		GraphicsState gstate = g.Save();
		g.SetClip(p, CombineMode.Intersect);
		using (GraphicsPath graphicsPath = new GraphicsPath())
		{
			graphicsPath.AddEllipse(onde.X - num2, onde.Y - num2, num2 * 2f, num2 * 2f);
			using PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath);
			pathGradientBrush.CenterColor = Color.FromArgb((int)(70f * (1f - ondeT)), 160, 175, 255);
			pathGradientBrush.SurroundColors = new Color[1] { Color.FromArgb((int)(20f * (1f - ondeT)), 255, 255, 255) };
			g.FillPath(pathGradientBrush, graphicsPath);
		}
		using (Pen pen = new Pen(Color.FromArgb((int)(150f * (1f - ondeT)), 200, 210, 255), Zx.P(2f)))
		{
			g.DrawEllipse(pen, onde.X - num2, onde.Y - num2, num2 * 2f, num2 * 2f);
		}
		g.Restore(gstate);
	}

	private void Cliquer(EventArgs e)
	{
		base.OnClick(e);
	}

	private void DessinerNeige(Graphics g)
	{
		float num = Math.Min(1f, Neige);
		if (num < 0.03f)
		{
			return;
		}
		g.SmoothingMode = SmoothingMode.AntiAlias;
		int width = base.Width;
		using (SolidBrush brush = new SolidBrush(Color.FromArgb((int)(230f * num), 250, 252, 255)))
		{
			g.FillRectangle(brush, Zx.P(11), 0f, width - Zx.P(22), Zx.P(2.4f));
		}
		for (int i = 0; i < 6; i++)
		{
			float num2 = 18f + (float)(width - 36) * ((float)i / 5f) + 9f * (float)Math.Sin(i * 3 + base.Top);
			float num3 = (4f + 9f * BanAnim.H(i, base.Top)) * num;
			using SolidBrush brush2 = new SolidBrush(Color.FromArgb((int)(220f * num), 210, 232, 255));
			g.FillPolygon(brush2, new PointF[3]
			{
				new PointF(num2 - Zx.P(2.4f), 1.5f),
				new PointF(num2 + Zx.P(2.4f), 1.5f),
				new PointF(num2, 1.5f + num3)
			});
		}
	}

	public Tuile()
	{
		Cursor = Cursors.Hand;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		SetStyle(ControlStyles.StandardDoubleClick, value: false);
		BackColor = Color.Transparent;
	}

	private void OuvrirRideau()
	{
		if (Rideau.Length == 0 || rideauSw != null)
		{
			return;
		}
		if (!Fenetre.Fluide)
		{
			Rideau = "";
			Invalidate();
			Devoile?.Invoke();
			return;
		}
		rideauSw = Stopwatch.StartNew();
		rideauTm = new Timer();
		rideauTm.Interval = 12;
		rideauTm.Tick += delegate
		{
			ouverture = Math.Min(1.0, rideauSw.Elapsed.TotalMilliseconds / RideauDuree);
			Invalidate();
			if (ouverture >= 1.0)
			{
				rideauTm.Stop();
				rideauTm.Dispose();
				Rideau = "";
				Devoile?.Invoke();
			}
		};
		Disposed += delegate
		{
			rideauTm?.Dispose();
		};
		rideauTm.Start();
	}

	/// <summary>Les deux pans du rideau (ouverture de 0 à 1) avec le nom du mod au milieu tant qu'il est fermé.</summary>
	private void PeindreRideau(Graphics g, Rectangle r)
	{
		double t = ouverture;
		double e = (t < 0.5) ? (4.0 * t * t * t) : (1.0 - Math.Pow(-2.0 * t + 2.0, 3.0) / 2.0);
		int moitie = r.Width / 2;
		int recul = (int)Math.Round((moitie + Zx.P(6)) * e);
		Rectangle rg = new Rectangle(r.X - recul, r.Y, moitie + 1, r.Height);
		Rectangle rd = new Rectangle(r.X + moitie + recul, r.Y, r.Width - moitie, r.Height);
		foreach (Rectangle p in new Rectangle[2] { rg, rd })
		{
			if (p.Right <= r.X || p.X >= r.Right)
			{
				continue;
			}
			using (LinearGradientBrush lg = new LinearGradientBrush(p, Color.FromArgb(38, 42, 58), Color.FromArgb(26, 29, 42), 90f))
			{
				g.FillRectangle(lg, p);
			}
			// plis du tissu
			int pli = Zx.P(16);
			for (int x = p.X; x < p.Right; x += pli)
			{
				Rectangle rp = new Rectangle(x, p.Y, pli, p.Height);
				using LinearGradientBrush lp = new LinearGradientBrush(new Rectangle(rp.X, rp.Y, rp.Width + 1, rp.Height), Color.FromArgb(26, 255, 255, 255), Color.FromArgb(34, 0, 0, 0), 0f);
				g.FillRectangle(lp, rp);
			}
		}
		// ombre sur les bords qui s'écartent
		if (e > 0.0 && e < 1.0)
		{
			using SolidBrush o = new SolidBrush(Color.FromArgb((int)(90.0 * (1.0 - e)), 0, 0, 0));
			g.FillRectangle(o, rg.Right, r.Y, Math.Max(0, rd.X - rg.Right), r.Height);
		}
		if (t < 0.35)
		{
			int a = (int)(255.0 * (1.0 - t / 0.35));
			Size sn = Lang.MeasureText(Rideau, fRideau, new Size(r.Width - Zx.P(40), Zx.P(80)), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
			int y = r.Y + (r.Height - sn.Height) / 2;
			string nouveau = Lang.T("NOUVEAU");
			Size sp = Lang.MeasureText(nouveau, fRideauP);
			Rectangle rp = new Rectangle(r.X + (r.Width - sp.Width - Zx.P(18)) / 2, y - Zx.P(34), sp.Width + Zx.P(18), Zx.P(22));
			using (GraphicsPath pp = Bouton.Rond(rp, rp.Height / 2))
			{
				using SolidBrush bp = new SolidBrush(Color.FromArgb(a, C.Orange));
				g.FillPath(bp, pp);
			}
			Lang.DrawText(g, nouveau, fRideauP, rp, Color.FromArgb(a, Color.White), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			Lang.DrawText(g, Rideau, fRideau, new Rectangle(r.X + Zx.P(20), y, r.Width - Zx.P(40), sn.Height + Zx.P(4)), Color.FromArgb(a, Color.White), TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
			Lang.DrawText(g, "Survolez pour découvrir", F.Etat, new Rectangle(r.X, y + sn.Height + Zx.P(10), r.Width, Zx.P(18)), Color.FromArgb(a * 2 / 3, 200, 206, 230), TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
		}
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		OuvrirRideau();
		survol = true;
		Anime();
		Invalidate();
		base.OnMouseEnter(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		survol = false;
		survolCoin = false;
		appui = false;
		Anime();
		Invalidate();
		base.OnMouseLeave(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Echelle.Peindre(e.Graphics, this, ech.V, Peint, ref tampon);
	}

	private void PeintRail(Graphics g, bool survole)
	{
		int w = base.Width;
		int h = base.Height;
		Rectangle rf = new Rectangle(Zx.P(8), Zx.P(3), w - Zx.P(16), h - Zx.P(6));
		if (survole || Choisie)
		{
			using GraphicsPath p = Bouton.Rond(rf, Zx.P(12));
			using SolidBrush b = new SolidBrush(Choisie ? Color.FromArgb(46, 120, 140, 255) : Color.FromArgb(22, 255, 255, 255));
			g.FillPath(b, p);
		}
		if (Choisie)
		{
			// repère de la page en cours
			using GraphicsPath pr = Bouton.Rond(new Rectangle(0, h / 2 - Zx.P(12), Zx.P(4), Zx.P(24)), Zx.P(2));
			using SolidBrush ba = new SolidBrush(C.Orange);
			g.FillPath(ba, pr);
		}
		Color ci = ((Choisie || survole) ? Color.White : Color.FromArgb(178, 188, 212));
		Lang.DrawText(g, Glyphe, fGRail, new Rectangle(0, Zx.P(9), w, Zx.P(26)), ci, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		Lang.DrawText(g, Titre, fTRail, new Rectangle(Zx.P(2), Zx.P(38), w - Zx.P(4), Zx.P(18)), (Choisie || survole) ? Color.FromArgb(235, 240, 255) : Color.FromArgb(150, 160, 186), TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
	}

	private void Peint(Graphics g)
	{
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.InterpolationMode = InterpolationMode.HighQualityBicubic;
		Rectangle r = new Rectangle(0, 0, base.Width - 1, base.Height - 1);
		if (!Compacte && Bascule >= 0)
		{
			int nb = Lang.MeasureText((Bascule == 1) ? "Activé" : "Désactivé", F.Etat).Width + Zx.P(66);
			zoneCoin = new Rectangle(base.Width - Zx.P(14) - nb, base.Height - Zx.P(38), nb, Zx.P(28));
		}
		else if (!Compacte && Coin.Length > 0)
		{
			int num = Lang.MeasureText(Coin, F.Etat).Width + Zx.P(44);
			zoneCoin = new Rectangle(base.Width - Zx.P(16) - num, base.Height - Zx.P(38), num, Zx.P(28));
		}
		bool flag = survol && !Inactive;
		if (Rail)
		{
			PeintRail(g, flag);
			return;
		}
		using (GraphicsPath graphicsPath = Bouton.Rond(r, Zx.P(10)))
		{
			using (SolidBrush brush = new SolidBrush(flag ? C.CarteSurvol : C.Carte))
			{
				g.FillPath(brush, graphicsPath);
			}
			if (Compacte)
			{
				Rectangle r2 = new Rectangle(Zx.P(16), (base.Height - Zx.P(52)) / 2, Zx.P(52), Zx.P(52));
				using (GraphicsPath path = Bouton.Rond(r2, Zx.P(10)))
				{
					using SolidBrush brush2 = new SolidBrush(Color.FromArgb(Inactive ? 30 : 60, C.Jade));
					g.FillPath(brush2, path);
				}
				Lang.DrawText(g, Glyphe, fG, r2, C.Jade, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
				Lang.DrawText(g, Titre, fT, new Rectangle(Zx.P(84), base.Height / 2 - Zx.P(26), base.Width - Zx.P(96), Zx.P(24)), C.Texte, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
				Lang.DrawText(g, Sous, F.Etat, new Rectangle(Zx.P(84), base.Height / 2 + Zx.P(2), base.Width - Zx.P(96), Zx.P(20)), C.Gris, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
			}
			else
			{
				int num2 = Math.Max(Zx.P(40), base.Height - Zx.P(116));
				Rectangle rectangle = new Rectangle(0, 0, base.Width, num2);
				g.SetClip(graphicsPath);
				if (Img != null)
				{
					if (cacheImg == null || cacheSrc != Img || cacheW != rectangle.Width || cacheH != rectangle.Height)
					{
						Reconstruire(rectangle);
					}
					g.SetClip(rectangle, CombineMode.Intersect);
					g.DrawImageUnscaled(cacheImg, 0, 0);
					// fondu vers la couleur actuelle de la case : au survol, plus de bande décalée
					int hf = Zx.P(34);
					Color cf = flag ? C.CarteSurvol : C.Carte;
					using (LinearGradientBrush fondu = new LinearGradientBrush(new Rectangle(0, rectangle.Bottom - hf - 1, base.Width, hf + 2), Color.FromArgb(0, cf), cf, 90f))
					{
						g.FillRectangle(fondu, 0, rectangle.Bottom - hf, base.Width, hf);
					}
					if (Rideau.Length > 0)
					{
						PeindreRideau(g, rectangle);
					}
				}
				else
				{
					using (LinearGradientBrush brush3 = new LinearGradientBrush(rectangle, C.Ligne, C.Carte, 60f))
					{
						g.FillRectangle(brush3, rectangle);
					}
					Lang.DrawText(g, Glyphe, fGg, rectangle, Color.FromArgb(140, C.Gris), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
				}
				g.ResetClip();
				if (Etiquette.Length > 0)
				{
					Size size = Lang.MeasureText(Etiquette, F.Etat);
					Rectangle r3 = new Rectangle(Zx.P(12), Zx.P(12), size.Width + Zx.P(18), Zx.P(24));
					using (GraphicsPath path2 = Bouton.Rond(r3, Zx.P(10)))
					{
						using SolidBrush brush4 = new SolidBrush(Color.FromArgb(200, C.Fond));
						g.FillPath(brush4, path2);
					}
					Lang.DrawText(g, Etiquette, F.Etat, r3, C.Texte, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
				}
				if (Prix.Length > 0)
				{
					Size size2 = Lang.MeasureText(Prix, F.Etat);
					Rectangle r4 = new Rectangle(base.Width - Zx.P(12) - size2.Width - Zx.P(20), Zx.P(12), size2.Width + Zx.P(20), Zx.P(24));
					using (GraphicsPath path3 = Bouton.Rond(r4, Zx.P(10)))
					{
						using SolidBrush brush5 = new SolidBrush(Color.FromArgb(235, PrixCouleur));
						g.FillPath(brush5, path3);
					}
					Lang.DrawText(g, Prix, F.Etat, r4, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
				}
				Lang.DrawText(g, Titre, fT, new Rectangle(Zx.P(16), num2 + Zx.P(10), base.Width - Zx.P(32), Zx.P(24)), C.Texte, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
				Lang.DrawText(g, Sous, F.Etat, new Rectangle(Zx.P(16), num2 + Zx.P(36), base.Width - Zx.P(32), Zx.P(34)), C.Gris, TextFormatFlags.EndEllipsis | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
				if (Badge.Length > 0)
				{
					Size size3 = Lang.MeasureText(Badge, F.Etat);
					Rectangle r5 = new Rectangle(Zx.P(16), base.Height - Zx.P(34), size3.Width + Zx.P(20), Zx.P(22));
					using (GraphicsPath path4 = Bouton.Rond(r5, Zx.P(10)))
					{
						using SolidBrush brush6 = new SolidBrush(Color.FromArgb(46, BadgeCouleur));
						g.FillPath(brush6, path4);
					}
					Lang.DrawText(g, Badge, F.Etat, r5, BadgeCouleur, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
				}
			}
			if (!Compacte && Bascule >= 0)
			{
				// interrupteur Activé / Désactivé
				bool on = Bascule == 1;
				using (GraphicsPath pz = Bouton.Rond(zoneCoin, zoneCoin.Height / 2))
				{
					using SolidBrush bz = new SolidBrush(survolCoin ? Color.FromArgb(40, 255, 255, 255) : Color.FromArgb(18, 255, 255, 255));
					g.FillPath(bz, pz);
				}
				Rectangle rs = new Rectangle(zoneCoin.Right - Zx.P(8) - Zx.P(36), zoneCoin.Y + (zoneCoin.Height - Zx.P(20)) / 2, Zx.P(36), Zx.P(20));
				using (GraphicsPath ps = Bouton.Rond(rs, rs.Height / 2))
				{
					using SolidBrush bs = new SolidBrush(on ? C.Vert : Color.FromArgb(70, 80, 110));
					g.FillPath(bs, ps);
				}
				int d = rs.Height - Zx.P(6);
				using (SolidBrush bp = new SolidBrush(Color.White))
				{
					g.FillEllipse(bp, on ? (rs.Right - Zx.P(3) - d) : (rs.X + Zx.P(3)), rs.Y + Zx.P(3), d, d);
				}
				Lang.DrawText(g, on ? "Activé" : "Désactivé", F.Etat, new Rectangle(zoneCoin.X + Zx.P(12), zoneCoin.Y, rs.X - zoneCoin.X - Zx.P(16), zoneCoin.Height), on ? C.Texte : C.Gris, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			}
			else if (!Compacte && Coin.Length > 0)
			{
				using (GraphicsPath path5 = Bouton.Rond(zoneCoin, Zx.P(8)))
				{
					using (SolidBrush brush7 = new SolidBrush(survolCoin ? C.JadeFonce : C.Fond))
					{
						g.FillPath(brush7, path5);
					}
					using Pen pen = new Pen(survolCoin ? C.Jade : C.Ligne);
					g.DrawPath(pen, path5);
				}
				Lang.DrawText(g, "\ue713", fGc, new Rectangle(zoneCoin.X + Zx.P(6), zoneCoin.Y, Zx.P(24), zoneCoin.Height), survolCoin ? Color.White : C.Jade, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
				Lang.DrawText(g, Coin, F.Etat, new Rectangle(zoneCoin.X + Zx.P(30), zoneCoin.Y, zoneCoin.Width - Zx.P(34), zoneCoin.Height), survolCoin ? Color.White : C.Texte, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			}
			if (Inactive)
			{
				using SolidBrush brush8 = new SolidBrush(Color.FromArgb(90, C.Fond));
				g.FillPath(brush8, graphicsPath);
			}
			if (flag || Choisie)
			{
				using GraphicsPath path6 = Bouton.Rond(new Rectangle(Zx.P(2), Zx.P(2), base.Width - Zx.P(5), base.Height - Zx.P(5)), Zx.P(9));
				using Pen pen2 = new Pen(Color.FromArgb(flag ? 70 : 45, C.Jade), Zx.P(3f));
				g.DrawPath(pen2, path6);
			}
			using (Pen pen3 = new Pen(Choisie ? C.Jade : (flag ? C.Jade : C.Ligne), Choisie ? Zx.P(2f) : 1f))
			{
				g.DrawPath(pen3, graphicsPath);
			}
			if (IndiceDecor >= 0 && Decor != null)
			{
				try
				{
					Decor.DecorTuile(g, IndiceDecor, base.Width, base.Height);
				}
				catch (Exception e)
				{
					Journal.Une("decor", e);
				}
			}
			try
			{
				DessinerOnde(g, graphicsPath);
			}
			catch (Exception e2)
			{
				Journal.Une("onde", e2);
			}
		}
		if (Neige > 0.03f)
		{
			try
			{
				DessinerNeige(g);
			}
			catch (Exception e3)
			{
				Journal.Une("neige", e3);
			}
		}
	}
}
