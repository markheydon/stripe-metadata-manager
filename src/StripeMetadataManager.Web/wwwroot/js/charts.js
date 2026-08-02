window.stripeMetadataCharts = {
  _reconnectHandlers: [],

  brandChartColors: function () {
    const style = getComputedStyle(document.documentElement);
    const fill = style.getPropertyValue('--color-brand-chart-fill').trim();
    const stroke = style.getPropertyValue('--color-brand-chart-stroke').trim();
    return {
      fill: fill || 'rgba(91, 79, 217, 0.7)',
      stroke: stroke || 'rgb(91, 79, 217)'
    };
  },

  destroyBarChart: function (canvasId) {
    const canvas = document.getElementById(canvasId);
    if (!canvas || typeof Chart === 'undefined') return true;

    const existing = Chart.getChart(canvas);
    if (existing) existing.destroy();
    return true;
  },

  renderBarChart: function (canvasId, labels, data) {
    const canvas = document.getElementById(canvasId);
    if (!canvas || typeof Chart === 'undefined') return false;

    const existing = Chart.getChart(canvas);
    if (existing) existing.destroy();

    if (labels.length === 0) {
      return true;
    }

    const colors = this.brandChartColors();
    const rowHeight = 28;
    canvas.height = Math.max(200, labels.length * rowHeight + 48);

    new Chart(canvas, {
      type: 'bar',
      data: {
        labels: labels,
        datasets: [{
          label: 'Usage %',
          data: data,
          backgroundColor: colors.fill,
          borderColor: colors.stroke,
          borderWidth: 1
        }]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        indexAxis: 'y',
        scales: {
          x: {
            beginAtZero: true,
            max: 100,
            title: { display: true, text: 'Usage %' }
          }
        },
        plugins: {
          legend: { display: false }
        }
      }
    });

    return true;
  },

  registerReconnectHandler: function (dotNetRef) {
    if (!dotNetRef) return;
    this._reconnectHandlers.push(dotNetRef);
  },

  unregisterReconnectHandler: function (dotNetRef) {
    if (!dotNetRef) return;
    const index = this._reconnectHandlers.indexOf(dotNetRef);
    if (index >= 0) this._reconnectHandlers.splice(index, 1);
  },

  notifyReconnect: function () {
    const handlers = this._reconnectHandlers.slice();
    for (const handler of handlers) {
      handler.invokeMethodAsync('OnCircuitReconnected').catch(function () { });
    }
  }
};
