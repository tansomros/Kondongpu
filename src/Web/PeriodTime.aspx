<%@ Page Title="รอบระยะเวลาการซื้อขายอ้อย" Language="vb" AutoEventWireup="false" MasterPageFile="~/Site.Master" CodeBehind="PeriodTime.aspx.vb" Inherits="Kondongpu.PeriodTime" %>
<%@ Import Namespace="System.Data" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <script type="text/javascript">
        function openModalMasterData(sender, uid) {
            $('#modal-window').modal('show');
            return false;
        }
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="app-page-title">
        <div class="page-title-wrapper">
            <div class="page-title-heading">
                <div class="page-title-icon">
                    <i class="lnr-calendar-full icon-gradient bg-primary"></i>
                </div>
                <div>รอบระยะเวลาการซื้อขายอ้อย
                    <div class="page-title-subheading">จัดการวันเริ่มต้นและวันสิ้นสุดการรับอ้อยในแต่ละปี</div>
                </div>
            </div>
        </div>
    </div>

    <section class="content">
        <div class="main-card mb-3 card">
            <div class="card-header">
                <i class="header-icon lnr-calendar-full icon-gradient bg-success"></i>รอบระยะเวลาการรับอ้อย
                <div class="btn-actions-pane-right">
                    <asp:LinkButton ID="cmdNew" runat="server" CssClass="btn btn-primary pull-right" Width="100">
                        <i class="fa fa-plus-circle"></i>เพิ่มใหม่
                    </asp:LinkButton>
                </div>
            </div>
            <div class="card-body">
                <div class="row table-responsive">
                    <asp:GridView ID="grdData" runat="server" CssClass="table table-hover"
                        CellPadding="2" GridLines="None" AutoGenerateColumns="False"
                        Font-Bold="False" AllowPaging="True">
                        <RowStyle BackColor="#F7F7F7" />
                        <Columns>
                            <asp:BoundField DataField="PeriodYear" HeaderText="ปี">
                                <HeaderStyle HorizontalAlign="Center" />
                                <ItemStyle HorizontalAlign="Left" Width="120px" />
                            </asp:BoundField>
                            <asp:BoundField DataField="StartDate" HeaderText="วันที่เริ่มรับอ้อย">
                                <HeaderStyle HorizontalAlign="Center" />
                                <ItemStyle HorizontalAlign="Left" Width="180px" />
                            </asp:BoundField>
                            <asp:BoundField DataField="EndDate" HeaderText="วันที่สิ้นสุดรับอ้อย">
                                <HeaderStyle HorizontalAlign="Center" />
                                <ItemStyle HorizontalAlign="Left" Width="180px" />
                            </asp:BoundField>
                            <asp:TemplateField>
                                <ItemTemplate>
                                    <asp:LinkButton ID="imgEdit" runat="server" Text="แก้ไข" CssClass="btn btn-primary" Width="60"
                                        CommandArgument='<%# DataBinder.Eval(Container.DataItem, "PeriodYear") %>' />
                                    <asp:LinkButton ID="imgDel" runat="server" Text="ลบ" CssClass="btn btn-danger" Width="60"
                                        CommandArgument='<%# DataBinder.Eval(Container.DataItem, "PeriodYear") %>' />
                                </ItemTemplate>
                                <ItemStyle HorizontalAlign="Center" VerticalAlign="Middle" Width="140px" />
                            </asp:TemplateField>
                        </Columns>
                        <FooterStyle BackColor="#507CD1" Font-Bold="True" ForeColor="White" />
                        <SelectedRowStyle BackColor="#D1DDF1" Font-Bold="True" ForeColor="#333333" />
                        <HeaderStyle CssClass="th" Font-Bold="True" />
                        <EditRowStyle BackColor="#2461BF" />
                        <AlternatingRowStyle BackColor="White" />
                        <PagerStyle CssClass="pagination-kdp" HorizontalAlign="Center" />
                    </asp:GridView>
                </div>
            </div>
        </div>

        <div id="modal-window" class="modal fade modal-window" role="dialog" data-backdrop="static"
            tabindex="-1" style="display: none;" aria-hidden="true">
            <div class="modal-dialog">
                <div class="modal-content">
                    <div class="modal-header">
                        <button type="button" class="close" data-dismiss="modal" aria-label="Close">
                            <span aria-hidden="true">&times;</span>
                        </button>
                        <h6 class="modal-title">กำหนดรอบระยะเวลาการรับอ้อย</h6>
                    </div>
                    <div class="modal-body">
                        <div class="row">
                            <div class="col-md-12">
                                <div class="form-group">
                                    <label>ปี</label>
                                    <asp:TextBox ID="txtPeriodYear" runat="server" CssClass="form-control text-center"
                                        MaxLength="4" placeholder="ปี พ.ศ." onkeypress="return AllowOnlyIntegers();"></asp:TextBox>
                                </div>
                            </div>
                            <div class="col-md-6">
                                <div class="form-group">
                                    <label>วันที่เริ่มรับอ้อย</label>
                                    <div class="input-group">
                                        <asp:TextBox ID="txtStartDate" runat="server" CssClass="form-control text-center"
                                            autocomplete="off" data-date-format="dd/mm/yyyy"
                                            data-date-language="th-th" data-provide="datepicker"
                                            onkeyup="chkstr(this,this.value)"></asp:TextBox>
                                        <div class="input-group-append">
                                            <span class="input-group-text"><i class="fa lnr-calendar-full"></i></span>
                                        </div>
                                    </div>
                                </div>
                            </div>
                            <div class="col-md-6">
                                <div class="form-group">
                                    <label>วันที่สิ้นสุดรับอ้อย</label>
                                    <div class="input-group">
                                        <asp:TextBox ID="txtEndDate" runat="server" CssClass="form-control text-center"
                                            autocomplete="off" data-date-format="dd/mm/yyyy"
                                            data-date-language="th-th" data-provide="datepicker"
                                            onkeyup="chkstr(this,this.value)"></asp:TextBox>
                                        <div class="input-group-append">
                                            <span class="input-group-text"><i class="fa lnr-calendar-full"></i></span>
                                        </div>
                                    </div>
                                </div>
                            </div>
                        </div>
                        <div class="row">
                            <div class="col-md-12 text-center">
                                <asp:Button ID="cmdSave" runat="server" CssClass="btn btn-primary" Width="100" Text="บันทึก"></asp:Button>
                                <asp:Button ID="cmdDelete" runat="server" CssClass="btn btn-danger" Width="100" Text="ลบ"></asp:Button>
                                <asp:Button ID="cmdClear" runat="server" CssClass="btn btn-secondary" Width="100" Text="ยกเลิก"></asp:Button>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </section>
</asp:Content>
