#nullable disable warnings
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.ChiTietTienNghi
{
    partial class FormDanhSachChiTietTienNghi
    {
        private System.ComponentModel.IContainer components = null;
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            dtgDanhSachTienNghiTheoLoaiPhong = new DataGridView();
            label1 = new Label();
            lblTenLoaiPhong = new Label();
            btnThoat = new Button();
            btnCapNhat = new Button();
            ((System.ComponentModel.ISupportInitialize)dtgDanhSachTienNghiTheoLoaiPhong).BeginInit();
            SuspendLayout();
            dtgDanhSachTienNghiTheoLoaiPhong.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dtgDanhSachTienNghiTheoLoaiPhong.Location = new Point(12, 141);
            dtgDanhSachTienNghiTheoLoaiPhong.Margin = new Padding(3, 4, 3, 4);
            dtgDanhSachTienNghiTheoLoaiPhong.Name = "dtgDanhSachTienNghiTheoLoaiPhong";
            dtgDanhSachTienNghiTheoLoaiPhong.RowHeadersWidth = 51;
            dtgDanhSachTienNghiTheoLoaiPhong.RowTemplate.Height = 24;
            dtgDanhSachTienNghiTheoLoaiPhong.Size = new Size(776, 415);
            dtgDanhSachTienNghiTheoLoaiPhong.TabIndex = 0;
            label1.AutoSize = true;
            label1.Font = new Font("Microsoft Sans Serif", 17F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label1.ForeColor = Color.Red;
            label1.Location = new Point(157, 26);
            label1.Name = "label1";
            label1.Size = new Size(496, 33);
            label1.TabIndex = 1;
            label1.Text = "DANH SÁCH TIỆN NGHI HIỆN CÓ";
            lblTenLoaiPhong.AutoSize = true;
            lblTenLoaiPhong.Font = new Font("Microsoft Sans Serif", 15F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblTenLoaiPhong.ForeColor = Color.Blue;
            lblTenLoaiPhong.Location = new Point(306, 90);
            lblTenLoaiPhong.Name = "lblTenLoaiPhong";
            lblTenLoaiPhong.Size = new Size(194, 29);
            lblTenLoaiPhong.TabIndex = 2;
            lblTenLoaiPhong.Text = "Tên loai phòng";
            btnThoat.BackColor = SystemColors.GradientActiveCaption;
            btnThoat.Font = new Font("Microsoft Sans Serif", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnThoat.Location = new Point(435, 587);
            btnThoat.Margin = new Padding(3, 4, 3, 4);
            btnThoat.Name = "btnThoat";
            btnThoat.Size = new Size(137, 59);
            btnThoat.TabIndex = 17;
            btnThoat.Text = "Thoát";
            btnThoat.UseVisualStyleBackColor = false;
            btnCapNhat.BackColor = Color.Moccasin;
            btnCapNhat.Font = new Font("Microsoft Sans Serif", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnCapNhat.Location = new Point(227, 587);
            btnCapNhat.Margin = new Padding(3, 4, 3, 4);
            btnCapNhat.Name = "btnCapNhat";
            btnCapNhat.Size = new Size(137, 59);
            btnCapNhat.TabIndex = 16;
            btnCapNhat.Text = "Thêm mới";
            btnCapNhat.UseVisualStyleBackColor = false;
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 656);
            Controls.Add(btnThoat);
            Controls.Add(btnCapNhat);
            Controls.Add(lblTenLoaiPhong);
            Controls.Add(label1);
            Controls.Add(dtgDanhSachTienNghiTheoLoaiPhong);
            Margin = new Padding(3, 4, 3, 4);
            Name = "FormDanhSachChiTietTienNghi";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Quản lý các tiện nghi theo loại phòng";
            ((System.ComponentModel.ISupportInitialize)dtgDanhSachTienNghiTheoLoaiPhong).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        private System.Windows.Forms.DataGridView dtgDanhSachTienNghiTheoLoaiPhong;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label lblTenLoaiPhong;
        private System.Windows.Forms.Button btnThoat;
        private System.Windows.Forms.Button btnCapNhat;
    }
}
