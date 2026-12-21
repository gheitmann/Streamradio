using System;
using System.Drawing;
using System.Windows.Forms;

namespace MediaPortal.GUI.MyStreamRadio
{
  public partial class crtDisplay : UserControl
  {
    public crtDisplay()
    {
      InitializeComponent();
    }

    #region events

    private void crtDisplay_Resize(object sender, EventArgs e)
    {
      OnResize();
    }
    private void crtDisplay_VisibleChanged(object sender, EventArgs e)
    {
      OnResize();
    }

    #endregion

    #region properties

    private string artist;
    public string Artist
    {
      get { return artist; }
      set
      {
        artist = value;
        lblArtist.Text = value;
      }
    }

    private string title;
    public string Title
    {
      get { return title; }
      set
      {
        title = value;
        lblTitle.Text = value;
      }
    }

    private string desciption;
    public string Desciption
    {
      get { return desciption; }
      set
      {
        desciption = value;
        lblDescription.Text = value;
      }
    }

    private string station;
    public string Station
    {
      get { return station; }
      set
      {
        station = value;
        picStation.ImageLocation = value;
      }
    }

    private string country;
    public string Country
    {
      get { return country; }
      set
      {
        country = value;
        picCountry.ImageLocation = value;
      }
    }

    #endregion

    private void OnResize()
    {
      int x = this.Width;
      int y = this.Height;

      int z = x / 6;

      lblArtist.Width = 4 * z;
      lblArtist.Height = y / 3;
      lblArtist.Location = new Point(z, 0);

      lblTitle.Width = 4 * z;
      lblTitle.Height = y / 3;
      lblTitle.Location = new Point(z, y / 3);

      lblDescription.Width = 4 * z;
      lblDescription.Height = y / 3;
      lblDescription.Location = new Point(z, y/ 3 * 2);

      picStation.Width = z;
      picStation.Height = y;
      picStation.Location = new Point(0, 0);

      picCountry.Width = z;
      picCountry.Height = y;
      picCountry.Location = new Point(z * 5, 0);

      // set fonts
      float currentSize = lblArtist.Font.SizeInPoints;
      float fl = (float)lblArtist.Height;
      currentSize = fl * 6 / 10;
      // set font all equal
      lblArtist.Font = new Font(lblArtist.Font.Name, currentSize, lblArtist.Font.Style);
      lblTitle.Font = new Font(lblTitle.Font.Name, currentSize, lblTitle.Font.Style);
      lblDescription.Font = new Font(lblDescription.Font.Name, currentSize, lblDescription.Font.Style);

      this.Invalidate();
      Application.DoEvents();

    }

   
  }
}
