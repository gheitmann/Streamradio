namespace MediaPortal.GUI.MyStreamRadio
{
  partial class crtDisplay
  {
    /// <summary> 
    /// Erforderliche Designervariable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary> 
    /// Verwendete Ressourcen bereinigen.
    /// </summary>
    /// <param name="disposing">True, wenn verwaltete Ressourcen gelöscht werden sollen; andernfalls False.</param>
    /// 
    
    protected override void Dispose(bool disposing)
    {
      if (disposing && (components != null))
      {
        components.Dispose();
      }
      base.Dispose(disposing);
    } 

    #region Vom Komponenten-Designer generierter Code

    /// <summary> 
    /// Erforderliche Methode für die Designerunterstützung. 
    /// Der Inhalt der Methode darf nicht mit dem Code-Editor geändert werden.
    /// </summary>
    private void InitializeComponent()
    {
      this.lblArtist = new System.Windows.Forms.Label();
      this.lblTitle = new System.Windows.Forms.Label();
      this.picStation = new System.Windows.Forms.PictureBox();
      this.picCountry = new System.Windows.Forms.PictureBox();
      this.lblDescription = new System.Windows.Forms.Label();
      ((System.ComponentModel.ISupportInitialize)(this.picStation)).BeginInit();
      ((System.ComponentModel.ISupportInitialize)(this.picCountry)).BeginInit();
      this.SuspendLayout();
      // 
      // lblArtist
      // 
      this.lblArtist.BackColor = System.Drawing.Color.White;
      this.lblArtist.Location = new System.Drawing.Point(84, 0);
      this.lblArtist.Name = "lblArtist";
      this.lblArtist.Size = new System.Drawing.Size(452, 34);
      this.lblArtist.TabIndex = 0;
      this.lblArtist.Text = "...";
      this.lblArtist.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
      // 
      // lblTitle
      // 
      this.lblTitle.BackColor = System.Drawing.Color.Gainsboro;
      this.lblTitle.Location = new System.Drawing.Point(84, 34);
      this.lblTitle.Name = "lblTitle";
      this.lblTitle.Size = new System.Drawing.Size(452, 34);
      this.lblTitle.TabIndex = 1;
      this.lblTitle.Text = "...";
      this.lblTitle.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
      // 
      // picStation
      // 
      this.picStation.BackColor = System.Drawing.Color.White;
      this.picStation.Location = new System.Drawing.Point(0, 0);
      this.picStation.Name = "picStation";
      this.picStation.Size = new System.Drawing.Size(93, 103);
      this.picStation.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
      this.picStation.TabIndex = 2;
      this.picStation.TabStop = false;
      // 
      // picCountry
      // 
      this.picCountry.BackColor = System.Drawing.Color.White;
      this.picCountry.Location = new System.Drawing.Point(531, 0);
      this.picCountry.Name = "picCountry";
      this.picCountry.Size = new System.Drawing.Size(106, 103);
      this.picCountry.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
      this.picCountry.TabIndex = 3;
      this.picCountry.TabStop = false;
      // 
      // lblDescription
      // 
      this.lblDescription.BackColor = System.Drawing.Color.White;
      this.lblDescription.Location = new System.Drawing.Point(87, 69);
      this.lblDescription.Name = "lblDescription";
      this.lblDescription.Size = new System.Drawing.Size(449, 34);
      this.lblDescription.TabIndex = 4;
      this.lblDescription.Text = "-";
      this.lblDescription.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
      // 
      // crtDisplay
      // 
      this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
      this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
      this.Controls.Add(this.lblDescription);
      this.Controls.Add(this.picCountry);
      this.Controls.Add(this.picStation);
      this.Controls.Add(this.lblTitle);
      this.Controls.Add(this.lblArtist);
      this.Name = "crtDisplay";
      this.Size = new System.Drawing.Size(626, 103);
      this.VisibleChanged += new System.EventHandler(this.crtDisplay_VisibleChanged);
      this.Resize += new System.EventHandler(this.crtDisplay_Resize);
      ((System.ComponentModel.ISupportInitialize)(this.picStation)).EndInit();
      ((System.ComponentModel.ISupportInitialize)(this.picCountry)).EndInit();
      this.ResumeLayout(false);

    }

    #endregion

    private System.Windows.Forms.Label lblArtist;
    private System.Windows.Forms.Label lblTitle;
    private System.Windows.Forms.PictureBox picStation;
    private System.Windows.Forms.PictureBox picCountry;
    private System.Windows.Forms.Label lblDescription;
  }
}
