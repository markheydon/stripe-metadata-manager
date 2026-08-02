window.stripeMetadataCharts = {
  brandChartColors: function () {
    const style = getComputedStyle(document.documentElement);
    return {
      fill: style.getPropertyValue('--color-brand-chart-fill').trim(),
      stroke: style.getPropertyValue('--color-brand-chart-stroke').trim()
    };
  },

  renderBarChart: function (canvasId, labels, data) {
    const canvas = document.getElementById(canvasId);
    if (!canvas || typeof Chart === 'undefined') return false;

    const existing = Chart.getChart(canvas);
    if (existing) existing.destroy();

    const colors = this.brandChartColors();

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
        scales: {
          y: {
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
  }
};
