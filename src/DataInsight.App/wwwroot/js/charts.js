// ECharts への薄いブリッジ。チャート仕様は C# 側で JSON として組み立てる。
window.dataInsightCharts = {
    render(id, optionJson) {
        const el = document.getElementById(id);
        if (!el || !window.echarts) return;
        const chart = echarts.getInstanceByDom(el) || echarts.init(el);
        chart.setOption(JSON.parse(optionJson), true);
    },
    dispose(id) {
        const el = document.getElementById(id);
        if (!el) return;
        const chart = echarts.getInstanceByDom(el);
        if (chart) chart.dispose();
    },
};

window.addEventListener('resize', () => {
    document.querySelectorAll('.echart').forEach((el) => {
        const chart = echarts.getInstanceByDom(el);
        if (chart) chart.resize();
    });
});
